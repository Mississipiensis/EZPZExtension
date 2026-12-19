// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;

namespace EZPZ.UI
{
    // Text drawn while the client's UI scale is still settling (the chat box closing, a menu opening)
    // keeps a soft look until something changes it; text that gets any change renders crisp. So a
    // moment after a window opens, each of its texts is changed once in a way that draws nothing (an
    // empty <b></b> after it), and then set back to exactly what it was. Both are in-place updates:
    // nothing is destroyed or recreated, so nothing flashes, windows shown under this one are
    // untouched, and a host that compares resends sees the same text it was first sent.
    // Only when a window opens: showing a window that is already open again (a HUD that refreshes)
    // never repeats it. Skipped for windows with RedrawOnce or NoAutoRedraw, and for input fields,
    // countdown text and text that fades in.
    internal static class AutoRedraw
    {
        private const float Delay = 0.3f;
        // Long enough that the two changes reach the client in separate frames: a host that merges a
        // frame's updates would otherwise send only the second, which changes nothing.
        private const float RestoreDelay = 0.15f;
        // A window closed and opened again within this gets no second redraw (a HUD redrawn by
        // destroying and showing it).
        private const int RearmMs = 3000;
        private const string Nothing = "<b></b>";

        private sealed class Pending
        {
            public BasePlayer Player;
            public string Key, Window, Parent;
            public List<KeyValuePair<string, string>> Texts;
            public bool Cancelled, FirstSent;
        }

        // Keys are "<Steam ID>/<window>".
        private static readonly Dictionary<string, Pending> ByWindow = new Dictionary<string, Pending>(StringComparer.Ordinal);
        private static readonly HashSet<string> Open = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, int> LastArmed = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly List<KeyValuePair<string, string>> Scratch = new List<KeyValuePair<string, string>>();

        internal static void Shown(BasePlayer player, BaseContainer root)
        {
            if (root.UnnamedRoot) return;
            string key = player.EzId() + "/" + root.Name;
            // Only a stop for a runaway plugin; players who leave are dropped by Prune.
            if (Open.Count > 50000) Open.Clear();
            bool wasOpen = !Open.Add(key);
            // Shown again before its redraw went out: the redraw waits for this copy instead.
            bool waiting = ByWindow.TryGetValue(key, out Pending old) && !old.FirstSent;
            Cancel(key);
            if (wasOpen && !waiting) return;
            if (root.NoRedraw || root.RedrawDelay > 0f || root.Elements == null) return;
            int now = Environment.TickCount;
            if (!waiting && LastArmed.TryGetValue(key, out int armed) && unchecked(now - armed) < RearmMs) return;
            Scratch.Clear();
            foreach (BaseContainer element in root.Elements)
                if (element is TextContainer text && !(text.FadeIn > 0f) && !(root.Fade.In > 0f)) text.AddDrawnText(Scratch);
            if (Scratch.Count == 0) return;
            Pending pending = new Pending { Player = player, Key = key, Window = root.Name, Parent = root.ParentName, Texts = new List<KeyValuePair<string, string>>(Scratch) };
            Scratch.Clear();
            if (LastArmed.Count > 50000) LastArmed.Clear();
            LastArmed[key] = now;
            ByWindow[key] = pending;
            if (Timers.Once(Delay, () => Step(pending)) == null) Remove(pending);
        }

        private static void Step(Pending pending)
        {
            if (pending.Cancelled) return;
            BasePlayer player = pending.Player;
            // Once the first change is out, the second always follows, so no text keeps the change.
            bool skip = player == null || !player.IsConnected || pending.Texts.Count == 0
                || (!pending.FirstSent && (player.IsDead() || Lifecycle.IsHidden(player)));
            if (skip || !UiPath.Add(player, PatchJson(pending.Texts, pending.FirstSent ? null : Nothing)) || pending.FirstSent)
            {
                Remove(pending);
                return;
            }
            pending.FirstSent = true;
            if (Timers.Once(RestoreDelay, () => Step(pending)) == null) Remove(pending);
        }

        private static string PatchJson(List<KeyValuePair<string, string>> texts, string suffix)
        {
            Json json = Json.Rent();
            json.BeginArray();
            foreach (KeyValuePair<string, string> text in texts)
            {
                json.BeginObject();
                json.Prop("name", text.Key);
                json.Prop("update", true);
                json.BeginArray("components");
                json.BeginObject();
                json.PropRaw("type", "UnityEngine.UI.Text");
                // Written the same way as the window's own text, so the restored value matches it exactly.
                json.Prop("text", suffix == null ? text.Value : text.Value + suffix);
                json.EndObject();
                json.EndArray();
                json.EndObject();
            }
            json.EndArray();
            return json.ToStringAndReturn();
        }

        private static void Remove(Pending pending)
        {
            pending.Cancelled = true;
            if (ByWindow.TryGetValue(pending.Key, out Pending current) && current == pending) ByWindow.Remove(pending.Key);
        }

        private static void Cancel(string key)
        {
            if (ByWindow.Count > 0 && ByWindow.TryGetValue(key, out Pending pending)) Remove(pending);
        }

        // Something was destroyed by name: a window (and the windows shown under it go with it on the
        // client), or one text on its own.
        internal static void Forget(BasePlayer player, string name)
        {
            if (player == null || string.IsNullOrEmpty(name)) return;
            string prefix = player.EzId() + "/";
            if (Open.Count > 0) Open.Remove(prefix + name);
            if (ByWindow.Count == 0) return;
            List<Pending> gone = null;
            foreach (Pending pending in ByWindow.Values)
            {
                if (!pending.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (pending.Window == name || pending.Parent == name) (gone ??= new List<Pending>()).Add(pending);
                else DropText(pending, name);
            }
            if (gone != null) foreach (Pending pending in gone) Remove(pending);
        }

        // A plugin changed these elements itself, so its values are newer than the ones kept here.
        internal static void Patched(BasePlayer player, EzPatch[] patches)
        {
            if (ByWindow.Count == 0 || player == null || patches == null) return;
            string prefix = player.EzId() + "/";
            foreach (Pending pending in ByWindow.Values)
            {
                if (!pending.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                foreach (EzPatch patch in patches)
                    if (patch?.Name != null) DropText(pending, patch.Name);
            }
        }

        // JSON sent as is: a pending window it draws again is dropped, and so is any text it names.
        internal static void Sent(BasePlayer player, string sent)
        {
            if (ByWindow.Count == 0 || player == null || sent == null) return;
            string prefix = player.EzId() + "/";
            List<Pending> gone = null;
            foreach (Pending pending in ByWindow.Values)
            {
                if (!pending.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (Names(sent, pending.Window)) { (gone ??= new List<Pending>()).Add(pending); continue; }
                for (int i = pending.Texts.Count - 1; i >= 0; i--)
                    if (Names(sent, pending.Texts[i].Key)) pending.Texts.RemoveAt(i);
            }
            if (gone != null) foreach (Pending pending in gone) Remove(pending);
        }

        // True when the JSON has an element with this name, written by EZPZ or Newtonsoft.
        private static bool Names(string json, string name)
        {
            string escaped = name.IndexOf('"') < 0 && name.IndexOf('\\') < 0 ? name : name.Replace("\\", "\\\\").Replace("\"", "\\\"");
            return json.IndexOf("\"name\":\"" + escaped + "\"", StringComparison.Ordinal) >= 0
                || json.IndexOf("\"name\": \"" + escaped + "\"", StringComparison.Ordinal) >= 0;
        }

        private static void DropText(Pending pending, string element)
        {
            for (int i = pending.Texts.Count - 1; i >= 0; i--)
            {
                string name = pending.Texts[i].Key;
                // A split text's lines go with it.
                if (name == element || (name.Length > element.Length && name.StartsWith(element, StringComparison.Ordinal) && name.IndexOf(".line", element.Length, StringComparison.Ordinal) == element.Length))
                    pending.Texts.RemoveAt(i);
            }
        }

        internal static void Prune(HashSet<ulong> connected)
        {
            PlayerKeys.Prune(Open, connected);
            PlayerKeys.Prune(LastArmed, connected);
            if (ByWindow.Count == 0) return;
            List<Pending> gone = null;
            foreach (Pending pending in ByWindow.Values)
                if (pending.Player == null || !connected.Contains(pending.Player.EzId())) (gone ??= new List<Pending>()).Add(pending);
            if (gone != null) foreach (Pending pending in gone) Remove(pending);
        }
    }
}
