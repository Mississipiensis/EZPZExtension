// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Text;

namespace EZPZ.UI
{
    // Counts what each window sends, for "ezpz.ui usage". Generated names are counted together.
    internal static class UiStats
    {
        private sealed class Count
        {
            public long Shows, ShowBytes, Updates, UpdateBytes, Destroys;
        }

        private static readonly Dictionary<string, Count> ByName = new Dictionary<string, Count>(StringComparer.Ordinal);
        private static DateTime _since = DateTime.UtcNow;
        private static bool _full; // the 2000 name cap was hit, so later windows are not counted

        private static Count Of(string name)
        {
            name = Key(name);
            if (!ByName.TryGetValue(name, out Count count))
            {
                if (ByName.Count >= 2000) { _full = true; return new Count(); }
                ByName[name] = count = new Count();
            }
            return count;
        }

        // A 16 character hex name was made by EZPZ, so it says nothing about which window it was.
        private static string Key(string name)
        {
            if (string.IsNullOrEmpty(name)) return "(unnamed)";
            if (name.Length != 16) return name;
            foreach (char c in name)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return name;
            return "(unnamed)";
        }

        internal static void Shown(string name, int bytes)
        {
            Count c = Of(name);
            c.Shows++;
            c.ShowBytes += bytes;
        }

        internal static void Updated(string name, int bytes, int players)
        {
            Count c = Of(name);
            c.Updates += players;
            c.UpdateBytes += (long)bytes * players;
        }

        internal static void Destroyed(string name)
        {
            if (ByName.TryGetValue(Key(name), out Count c)) c.Destroys++;
        }

        internal static void Reset()
        {
            ByName.Clear();
            _full = false;
            _since = DateTime.UtcNow;
        }

        // filter, when given, keeps only windows whose name contains it.
        internal static string Report(string filter = null)
        {
            List<KeyValuePair<string, Count>> rows = new List<KeyValuePair<string, Count>>(ByName);
            if (!string.IsNullOrEmpty(filter)) rows.RemoveAll(r => r.Key.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0);
            rows.Sort((a, b) => (b.Value.ShowBytes + b.Value.UpdateBytes).CompareTo(a.Value.ShowBytes + a.Value.UpdateBytes));
            TimeSpan span = DateTime.UtcNow - _since;
            long shows = 0, updates = 0, bytes = 0;
            foreach (KeyValuePair<string, Count> row in rows)
            {
                shows += row.Value.Shows;
                updates += row.Value.Updates;
                bytes += row.Value.ShowBytes + row.Value.UpdateBytes;
            }
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(FormattableString.Invariant($"EZPZ UI sent over the last {(int)span.TotalHours}h {span.Minutes}m: {shows:N0} windows, {updates:N0} updates, {bytes / 1024.0:N0} KB."));
            sb.AppendLine("Busiest first: window, shows, updates, closes, KB");
            int shown = 0;
            foreach (KeyValuePair<string, Count> row in rows)
            {
                if (++shown > 25) { sb.AppendLine($"  ...and {rows.Count - 25} more"); break; }
                Count c = row.Value;
                sb.AppendLine(FormattableString.Invariant($"  {row.Key}  {c.Shows:N0}  {c.Updates:N0}  {c.Destroys:N0}  {(c.ShowBytes + c.UpdateBytes) / 1024.0:N1}"));
            }
            if (rows.Count == 0) sb.AppendLine("  nothing yet");
            if (_full) sb.AppendLine("  (stopped counting new windows after 2000 names; \"ezpz.ui usage reset\" starts over)");
            sb.Append("\"ezpz.ui usage <part of a name>\" shows only matching windows; \"ezpz.ui usage reset\" starts the count again.");
            return sb.ToString();
        }
    }

    // Finds windows that run off the screen on common screen shapes, for "ezpz.ui layout". It only
    // looks at windows hung straight off a layer, where the screen size is known. Nothing is printed
    // on its own; the command lists what it found.
    internal static class LayoutCheck
    {
        private static readonly Dictionary<string, string> Found = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly HashSet<string> Checked = new HashSet<string>(StringComparer.Ordinal);
        private static bool _full; // the 2000 name cap was hit, so later windows are not checked
        private static readonly HashSet<string> Layers = new HashSet<string>(StringComparer.Ordinal) { "Overall", "Overlay", "Hud", "Hud.Menu", "Under" };

        // The game scales UI to a height of 720, so the width depends on the screen's shape.
        private static readonly (string Shape, float Width)[] Shapes = { ("4:3", 960f), ("16:10", 1152f), ("16:9", 1280f) };

        internal static void Check(BaseContainer root)
        {
            if (root?.Name == null || root.UnnamedRoot || root.ParentName == null || !Layers.Contains(root.ParentName)) return;
            lock (Checked)
            {
                if (Checked.Count >= 2000) { _full = true; return; }
                if (!Checked.Add(root.Name)) return;
            }
            Anchor a = root.Anchor;
            Offset o = root.Offset;
            float bottom = a.Min.y * 720f + o.Min.y, top = a.Max.y * 720f + o.Max.y;
            string problem = null;
            if (bottom < -1f) problem = $"runs {-bottom:0} below the bottom edge";
            else if (top > 721f) problem = $"runs {top - 720f:0} above the top edge";
            else
            {
                foreach ((string shape, float width) in Shapes)
                {
                    float left = a.Min.x * width + o.Min.x, right = a.Max.x * width + o.Max.x;
                    if (left < -1f) { problem = $"runs {-left:0} past the left edge on {shape} screens"; break; }
                    if (right > width + 1f) { problem = $"runs {right - width:0} past the right edge on {shape} screens"; break; }
                }
            }
            if (problem == null) return;
            lock (Found)
            {
                if (Found.Count < 200) Found[root.Name] = problem;
            }
        }

        internal static string Report()
        {
            StringBuilder sb = new StringBuilder("Windows that run off the screen (checked once each, at 4:3, 16:10 and 16:9):");
            lock (Found)
            {
                if (Found.Count == 0) sb.Append("\n  none found so far");
                foreach (KeyValuePair<string, string> pair in Found) sb.Append("\n  ").Append(pair.Key).Append(": ").Append(pair.Value);
            }
            if (_full) sb.Append("\n  (stopped checking new windows after 2000 names; later windows were not checked)");
            return sb.ToString();
        }
    }
}
