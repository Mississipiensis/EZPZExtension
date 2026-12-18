// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Globalization;
using Oxide.Core;
#if FERRITE
using Ferrite;
using Ferrite.UI;
#else
using UnityEngine;
using UnityEngine.UI;
#endif

namespace EZPZ.UI
{
    // Each player's own UI size, for windows that call ScaleForPlayer. 1 is as built.
    //
    //   EzScale.Set(player, 1.25f);
    public static class EzScale
    {
        public const float Min = 0.5f, Max = 2f;

        private static readonly Dictionary<ulong, float> Sizes = new Dictionary<ulong, float>();

        // Rounded to the nearest 0.05, so windows shown to many players are built once per size in use.
        public static void Set(BasePlayer player, float scale)
        {
            if (player == null) return;
            scale = (float)Math.Round(Math.Max(Min, Math.Min(Max, scale)) * 20f) / 20f;
            if (scale == 1f) Sizes.Remove(player.EzId());
            else Sizes[player.EzId()] = scale;
        }

        public static float Of(BasePlayer player) => player != null && Sizes.TryGetValue(player.EzId(), out float s) ? s : 1f;

        public static float Of(ulong playerId) => Sizes.TryGetValue(playerId, out float s) ? s : 1f;
    }

    // Named looks players can choose between. Pass EzTheme.For(player) as the preset to EzPrefab
    // pieces and the whole window follows the player's choice.
    //
    //   EzTheme.Register("ocean", myPreset);
    //   EzTheme.Choose(player, "ocean");
    //   EzPrefab.Background("shop", Layer.Overall, anchor, offset, EzTheme.For(player));
    public static class EzTheme
    {
        public const string Default = "default";

        private static readonly Dictionary<string, StylePreset> Themes = new Dictionary<string, StylePreset>(StringComparer.OrdinalIgnoreCase)
        {
            [Default] = new StylePreset(),
            ["light"] = Light(),
            ["contrast"] = Contrast(),
        };

        private static readonly Dictionary<ulong, string> Chosen = new Dictionary<ulong, string>();

        public static IEnumerable<string> Names => Themes.Keys;

        public static void Register(string name, StylePreset preset)
        {
            if (!string.IsNullOrEmpty(name) && preset != null) Themes[name] = preset;
        }

        // Returns false when no theme has that name.
        public static bool Choose(BasePlayer player, string name)
        {
            if (player == null || name == null || !Themes.ContainsKey(name)) return false;
            if (string.Equals(name, Default, StringComparison.OrdinalIgnoreCase)) Chosen.Remove(player.EzId());
            else Chosen[player.EzId()] = name;
            return true;
        }

        public static string NameFor(BasePlayer player) => player != null && Chosen.TryGetValue(player.EzId(), out string name) ? name : Default;

        public static StylePreset For(BasePlayer player)
            => Themes.TryGetValue(NameFor(player), out StylePreset preset) ? preset : Themes[Default];

        public static StylePreset Get(string name) => name != null && Themes.TryGetValue(name, out StylePreset preset) ? preset : null;

        private static StylePreset Light()
        {
            StylePreset p = new StylePreset();
            p.Background.ImageColor = new Color("E6E6E1", 0.96f);
            p.Panel.ImageColor = new Color("000000", 0.08f);
            p.Header.ImageColor = new Color("C9C9C2", 1f);
            p.Button.ImageColor = new Color("C9C9C2", 1f);
            p.Button.FontColor = new Color("1E1E1E", 1f);
            p.DisabledButton.ImageColor = new Color("C9C9C2", 0.6f);
            p.Title.FontColor = new Color("1E1E1E", 1f);
            p.Header.FontColor = new Color("1E1E1E", 1f);
            p.Dropdown.ImageColor = new Color("C9C9C2", 1f);
            p.DropdownBody.ImageColor = new Color("E6E6E1", 0.98f);
            p.DropdownItem.ImageColor = new Color("000000", 0.08f);
            return p;
        }

        private static StylePreset Contrast()
        {
            StylePreset p = new StylePreset();
            p.Background.ImageColor = new Color("000000", 0.98f);
            p.Panel.ImageColor = new Color("FFFFFF", 0.22f);
            p.Header.ImageColor = new Color("333333", 1f);
            p.Button.ImageColor = new Color("444444", 1f);
            p.Button.FontColor = Color.White;
            p.Title.FontColor = new Color("FFE14D", 1f);
            return p;
        }
    }

    // A bar that empties as a client-side countdown runs. The client counts the seconds by itself;
    // the server moves the bar at most twice a second.
    //
    //   EzCountdown.Create(hud, "raid", Anchor.FullStretch, Offset.zero, 300, red);
    //   EzUI.Show(player, hud);
    //   EzCountdown.Start(player, "raid", 300, p => RaidOver(p));
    public static class EzCountdown
    {
        private sealed class Running
        {
            public int Id;
            public Oxide.Core.Plugins.Plugin Owner;
        }

        private static readonly Dictionary<string, Running> Active = new Dictionary<string, Running>(StringComparer.Ordinal);
        private static int _ids;

        // The bar is named as given; its fill is "<name>.fill" and its text "<name>.text". text is where
        // the time goes, written %TIME_LEFT%.
        public static BaseContainer Create(BaseContainer parent, string name, Anchor anchor, Offset offset, int seconds, Color fill,
            string text = "%TIME_LEFT%", CountdownComponent.TimerFormat format = CountdownComponent.TimerFormat.MinutesSeconds, int fontSize = 12)
        {
            BaseContainer bar = EzBar.Create(parent, name, anchor, offset, 1f, fill);
            TextContainer label = TextContainer.Create(bar, Anchor.FullStretch, Offset.zero)
                .WithText(text).WithSize(fontSize).WithAlignment(TextAnchor.MiddleCenter).WithColor(Color.White);
            label.WithName(name + ".text");
            label.WithCountdown(new CountdownComponent(Math.Max(0, seconds)).WithTimerFormat(format).WithDestroyIfDone(false));
            return bar;
        }

        // Starts moving the bar of a countdown the player was shown. onDone runs when it reaches zero,
        // unless the countdown was closed with EzUI.Destroy first.
        // The plugin is taken from onDone when it is a method or lambda of the plugin.
        public static void Start(BasePlayer player, string name, float seconds, Action<BasePlayer> onDone = null)
            => Run(onDone?.Target as Oxide.Core.Plugins.Plugin, player, name, seconds, onDone);

        // The same, stopping by itself (without running onDone) when owner unloads.
        public static void Start(Oxide.Core.Plugins.Plugin owner, BasePlayer player, string name, float seconds, Action<BasePlayer> onDone = null)
            => Run(owner, player, name, seconds, onDone);

        private static void Run(Oxide.Core.Plugins.Plugin owner, BasePlayer player, string name, float seconds, Action<BasePlayer> onDone)
        {
            if (player == null || string.IsNullOrEmpty(name) || seconds <= 0f) return;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Run(owner, player, name, seconds, onDone));
                return;
            }
            string key = player.EzId() + "/" + name;
            Running run = new Running { Id = ++_ids, Owner = owner };
            Active[key] = run;
            float step = Math.Max(0.5f, seconds / 200f);
            int started = Environment.TickCount;
            void Tick()
            {
                if (!Active.TryGetValue(key, out Running now) || now != run) return;
                if (run.Owner != null && !run.Owner.IsLoaded) { Active.Remove(key); return; }
                if (player == null || !player.IsConnected) { Active.Remove(key); return; }
                float left = Math.Max(0f, seconds - unchecked(Environment.TickCount - started) / 1000f);
                EzBar.Set(player, name, left / seconds);
                if (left <= 0f)
                {
                    Active.Remove(key);
                    onDone?.Invoke(player);
                    return;
                }
                Timers.Once(Math.Min(step, left), Tick);
            }
            Timers.Once(step, Tick);
        }

        public static void Stop(BasePlayer player, string name)
        {
            if (player != null && Active.Count > 0 && name != null) Active.Remove(player.EzId() + "/" + name);
        }

        internal static bool AnyFor(BasePlayer player)
        {
            if (Active.Count == 0) return false;
            string prefix = player.EzId() + "/";
            foreach (string key in Active.Keys)
                if (key.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        // Stops the player's countdowns running on any part of a closed window but its root. Walks the
        // few running countdowns rather than building a key for every part.
        internal static void StopWithin(BasePlayer player, List<BaseContainer> elements)
        {
            if (player == null || elements == null || elements.Count < 2 || Active.Count == 0) return;
            string prefix = player.EzId() + "/";
            BaseContainer root = elements[0];
            List<string> stop = null;
            foreach (string key in Active.Keys)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                foreach (BaseContainer element in elements)
                {
                    if (element == root || string.IsNullOrEmpty(element.Name)) continue;
                    if (element.Name.Length == key.Length - prefix.Length && string.CompareOrdinal(key, prefix.Length, element.Name, 0, element.Name.Length) == 0)
                    {
                        (stop ??= new List<string>()).Add(key);
                        break;
                    }
                }
            }
            if (stop != null) foreach (string key in stop) Active.Remove(key);
        }

        internal static void Prune(HashSet<ulong> connected) => PlayerKeys.Prune(Active, connected);
    }

    // Small input controls. Each one keeps its value per player and changes in place when used.
    public static class EzInputs
    {
        private static readonly Dictionary<string, float> Values = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly HashSet<string> Open = new HashSet<string>(StringComparer.Ordinal);
        // For each open dropdown list, the window its dropdown is in, so closing that window forgets the list.
        private static readonly Dictionary<string, string> OpenRoot = new Dictionary<string, string>(StringComparer.Ordinal);

        private static string Key(BasePlayer player, string name) => player.EzId() + "/" + name;

        // The client drops an open list with the window it hangs in; this forgets it here too, so the next
        // click on the dropdown opens it again. Called by EzUI when a window is closed.
        internal static void WindowClosed(BasePlayer player, string window)
        {
            if (player == null || window == null || OpenRoot.Count == 0) return;
            string prefix = player.EzId() + "/";
            List<string> closed = null;
            foreach (KeyValuePair<string, string> pair in OpenRoot)
                if (pair.Value == window && pair.Key.StartsWith(prefix, StringComparison.Ordinal)) (closed ??= new List<string>()).Add(pair.Key);
            if (closed == null) return;
            foreach (string key in closed)
            {
                OpenRoot.Remove(key);
                Open.Remove(key);
                string list = key.Substring(prefix.Length) + ".list";
                CommandCallbackHandler.ForgetWindow(player.EzId(), list);
                Lifecycle.Forget(player, list);
                OpenWindows.Closed(player, list);
            }
        }

        private static void Remember(BasePlayer player, string name, float value)
        {
            // Players who leave are dropped by Prune; this only stops a runaway plugin.
            if (Values.Count > 200000) Values.Clear();
            Values[Key(player, name)] = value;
        }

        // The value a stepper, slider or dropdown last had for the player, or fallback.
        public static float ValueOf(BasePlayer player, string name, float fallback = 0f)
            => player != null && Values.TryGetValue(Key(player, name), out float v) ? v : fallback;

        internal static void Prune(HashSet<ulong> connected)
        {
            PlayerKeys.Prune(Values, connected);
            PlayerKeys.Prune(Open, connected);
            PlayerKeys.Prune(OpenRoot, connected);
        }

        // A text box that runs onSearch with what the player typed when they press Enter or click away.
        public static InputFieldContainer SearchBox(BaseContainer parent, Anchor anchor, Offset offset, CommandCallbackHandler callbacks, string name,
            Action<BasePlayer, string> onSearch, string text = "", StylePreset preset = null)
        {
            InputFieldContainer field = EzPrefab.Input(parent, anchor, offset, text ?? string.Empty, preset);
            field.WithCharacterLimit(64);
            field.WithCallback(callbacks, arg =>
            {
                BasePlayer p = arg?.Connection?.player as BasePlayer;
                if (p == null) return;
                onSearch?.Invoke(p, Typed(arg));
            }, name);
            return field;
        }

        // [-] value [+]. The value stays between min and max; onChange gets each new value.
        // The label is "<name>.value"; format is a .NET number format such as "0" or "0.0".
        public static BaseContainer Stepper(BaseContainer parent, Anchor anchor, Offset offset, CommandCallbackHandler callbacks, BasePlayer player, string name,
            float value, float min, float max, float step, Action<BasePlayer, float> onChange, string format = "0", StylePreset preset = null)
        {
            value = Clamp(value, min, max);
            Remember(player, name, value);
            BaseContainer box = BaseContainer.Create(parent, anchor, offset);
            box.WithName(name);
            float side = Math.Max(16f, offset.Height > 0f ? offset.Height : 24f);
            EzPrefab.TextButton(box, Anchor.LeftStretch, new Offset(0f, 0f, side, 0f), "-", preset: preset)
                .WithCallback(callbacks, arg => Step(arg, name, -step, value, min, max, format, onChange), $"{player.UserIDString}.{name}.down", 0.1f, EzSound.Click);
            TextContainer label = TextContainer.Create(box, Anchor.FullStretch, new Offset(side, 0f, -side, 0f))
                .WithText(value.ToString(format, CultureInfo.InvariantCulture)).WithAlignment(TextAnchor.MiddleCenter).WithColor(Color.White);
            label.WithName(name + ".value");
            EzPrefab.TextButton(box, Anchor.RightStretch, new Offset(-side, 0f, 0f, 0f), "+", preset: preset)
                .WithCallback(callbacks, arg => Step(arg, name, step, value, min, max, format, onChange), $"{player.UserIDString}.{name}.up", 0.1f, EzSound.Click);
            return box;
        }

        private static void Step(ConsoleSystem.Arg arg, string name, float by, float shown, float min, float max, string format, Action<BasePlayer, float> onChange)
        {
            BasePlayer p = arg?.Connection?.player as BasePlayer;
            if (p == null) return;
            // A player the window was shown to without their own value starts from the value drawn.
            float before = ValueOf(p, name, shown);
            float value = Clamp((float)Math.Round(before + by, 4), min, max);
            if (value == before) return;
            Remember(p, name, value);
            EzUI.Update(p, EzPatch.Text(name + ".value", value.ToString(format, CultureInfo.InvariantCulture)));
            onChange?.Invoke(p, value);
        }

        // A bar the player clicks along to pick a value from min to max in the given number of steps
        // (2 to 50). The bar is "<name>" with its fill "<name>.fill".
        public static BaseContainer Slider(BaseContainer parent, Anchor anchor, Offset offset, CommandCallbackHandler callbacks, BasePlayer player, string name,
            float value, float min, float max, int steps, Color fill, Action<BasePlayer, float> onChange)
        {
            steps = Math.Max(2, Math.Min(50, steps));
            value = Clamp(value, min, max);
            Remember(player, name, value);
            BaseContainer bar = EzBar.Create(parent, name, anchor, offset, Fraction(value, min, max), fill);
            for (int i = 0; i < steps; i++)
            {
                int at = i;
                float x0 = (float)i / steps, x1 = (float)(i + 1) / steps;
                ButtonContainer.Create(bar, new Anchor(x0, 0f, x1, 1f), Offset.zero).WithColor(Color.Clear)
                    .WithCallback(callbacks, arg =>
                    {
                        BasePlayer p = arg?.Connection?.player as BasePlayer;
                        if (p == null) return;
                        // The first segment picks min and the last picks max.
                        float picked = min + (max - min) * at / (steps - 1);
                        Remember(p, name, picked);
                        EzBar.Set(p, name, Fraction(picked, min, max));
                        onChange?.Invoke(p, picked);
                    }, $"{player.UserIDString}.{name}.{at}", 0.05f);
            }
            return bar;
        }

        // A button showing the chosen option that opens a list of the others below it. Keep it near the
        // end of its parent so the open list draws over the parent's other pieces. The label is
        // "<name>.label" and the list "<name>.list".
        public static BaseContainer Dropdown(BaseContainer parent, Anchor anchor, Offset offset, CommandCallbackHandler callbacks, BasePlayer player, string name,
            IList<string> options, int selected, Action<BasePlayer, int> onPick, StylePreset preset = null)
        {
            if (options == null || options.Count == 0) throw new ArgumentException("A dropdown needs at least one option.", nameof(options));
            if (parent == null) throw new ArgumentNullException(nameof(parent), "A dropdown hangs off a parent; create the window first.");
            selected = Math.Max(0, Math.Min(options.Count - 1, selected));
            Remember(player, name, selected);
            Open.Remove(Key(player, name));
            OpenRoot.Remove(Key(player, name));
            StylePreset p = preset ?? parent.Root?.Preset ?? new StylePreset();
            string parentName = parent.Name;
            BaseContainer root = parent.Root ?? parent;
            ImageContainer box = ImageContainer.Create(parent, anchor, offset).WithStyle(p.Dropdown);
            box.WithName(name);
            TextContainer label = TextContainer.Create(box, Anchor.FullStretch, new Offset(8f, 0f, -22f, 0f))
                .WithStyle(p.Dropdown).WithText(options[selected]).WithAlignment(TextAnchor.MiddleLeft);
            label.WithName(name + ".label");
            TextContainer.Create(box, Anchor.RightStretch, new Offset(-20f, 0f, -4f, 0f)).WithStyle(p.Dropdown).WithText("▼").WithAlignment(TextAnchor.MiddleCenter).WithSize(10);
            ButtonContainer.Create(box, Anchor.FullStretch, Offset.zero).WithColor(Color.Clear)
                .WithCallback(callbacks, arg =>
                {
                    BasePlayer pl = arg?.Connection?.player as BasePlayer;
                    if (pl != null) Toggle(pl, callbacks, name, parentName, anchor, offset, options, onPick, p, root);
                }, $"{player.UserIDString}.{name}.open", 0.2f, EzSound.Click);
            return box;
        }

        private static void Toggle(BasePlayer player, CommandCallbackHandler callbacks, string name, string parentName, Anchor anchor, Offset offset,
            IList<string> options, Action<BasePlayer, int> onPick, StylePreset p, BaseContainer root)
        {
            string list = name + ".list";
            if (!Open.Add(Key(player, name)))
            {
                Open.Remove(Key(player, name));
                OpenRoot.Remove(Key(player, name));
                EzUI.Destroy(player, list);
                return;
            }
            if (root != null) OpenRoot[Key(player, name)] = root.Name;
            // The list hangs under the button, in the same parent, at the button's width.
            float row = Math.Max(20f, offset.Height > 0f ? offset.Height : 24f);
            Anchor below = new Anchor(anchor.Min.x, anchor.Min.y, anchor.Max.x, anchor.Min.y);
            ImageContainer body = ImageContainer.Create(list, parentName, below, new Offset(offset.Min.x, offset.Min.y - row * options.Count - 2f, offset.Max.x, offset.Min.y - 2f))
                .WithStyle(p.DropdownBody);
            body.DestroyExisting();
            for (int i = 0; i < options.Count; i++)
            {
                int at = i;
                float top = -row * i;
                ImageContainer.Create(body, Anchor.TopStretch, new Offset(2f, top - row + 1f, -2f, top - 1f)).WithStyle(p.DropdownItem)
                    .WithChildren(item =>
                    {
                        TextContainer.Create(item, Anchor.FullStretch, new Offset(6f, 0f, -6f, 0f)).WithStyle(p.Dropdown).WithText(options[at]).WithAlignment(TextAnchor.MiddleLeft);
                        ButtonContainer.Create(item, Anchor.FullStretch, Offset.zero).WithColor(Color.Clear)
                            .WithCallback(callbacks, arg =>
                            {
                                BasePlayer pl = arg?.Connection?.player as BasePlayer;
                                if (pl == null) return;
                                Open.Remove(Key(pl, name));
                                OpenRoot.Remove(Key(pl, name));
                                EzUI.Destroy(pl, list);
                                Remember(pl, name, at);
                                EzUI.Update(pl, EzPatch.Text(name + ".label", options[at]));
                                onPick?.Invoke(pl, at);
                            }, $"{player.UserIDString}.{name}.pick.{at}", 0.2f, EzSound.Click);
                    });
            }
            // Read when clicked, since ScaleForPlayer is often called on the window after its parts are built.
            if (root != null && root.Scalable) body.ScaleForPlayer();
            EzUI.Show(player, body);
        }

        // The words after the callback name. Read one by one, since each engine keeps them in its own type.
        private static string Typed(ConsoleSystem.Arg arg)
        {
            int count = arg.Args?.Length ?? 0;
            if (count < 2) return string.Empty;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 1; i < count; i++)
            {
                string word = arg.GetString(i);
                if (string.IsNullOrEmpty(word)) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(word);
            }
            return sb.ToString().Trim();
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;

        private static float Fraction(float v, float min, float max) => max > min ? (v - min) / (max - min) : 0f;
    }
}
