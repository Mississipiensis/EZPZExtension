// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Oxide.Core;

namespace EZPZ.UI
{
    // Windows that react to the player's state on their own: hidden while dead and brought back after
    // respawn (HideOnDeath), and sent once more a moment after opening so their text renders crisp
    // (RedrawOnce). Main thread only; EzUI calls in here after a window was actually sent.
    internal static class Lifecycle
    {
        private sealed class Kept
        {
            public string Json;
            public Action<BasePlayer> Restore;
        }

        private sealed class PlayerWindows
        {
            public BasePlayer Player;
            public bool Hidden;
            public readonly Dictionary<string, Kept> Windows = new Dictionary<string, Kept>();
        }

        private static readonly Dictionary<ulong, PlayerWindows> Players = new Dictionary<ulong, PlayerWindows>();
        private static object _watch;

        // Shows are counted per player and window, so a redraw only goes out if the window wasn't shown
        // again or closed in the meantime.
        private static readonly Dictionary<string, int> ShowCount = new Dictionary<string, int>();

        internal static bool IsHidden(BasePlayer player) => player != null && Players.TryGetValue(player.userID, out PlayerWindows p) && p.Hidden;

        // A window marked HideOnDeath was shown (or held back because the player is dead).
        internal static void Keep(BasePlayer player, BaseContainer root, string json)
        {
            if (!Players.TryGetValue(player.userID, out PlayerWindows p))
                Players[player.userID] = p = new PlayerWindows { Player = player, Hidden = player.IsDead() };
            p.Player = player;
            p.Windows[root.Name] = new Kept { Json = json, Restore = root.OnRestore };
            StartWatching();
        }

        internal static void Forget(BasePlayer player, string name)
        {
            if (player == null || !Players.TryGetValue(player.userID, out PlayerWindows p)) return;
            p.Windows.Remove(name);
            if (p.Windows.Count == 0) Players.Remove(player.userID);
            ShowCount.Remove(player.userID + "/" + name);
        }

        internal static void Shown(BasePlayer player, BaseContainer root, string json)
        {
            string key = player.userID + "/" + root.Name;
            ShowCount.TryGetValue(key, out int count);
            ShowCount[key] = ++count;
            if (root.RedrawDelay <= 0f) return;
            int shown = count;
            Timers.Once(root.RedrawDelay, () =>
            {
                if (player == null || !player.IsConnected || !ShowCount.TryGetValue(key, out int now) || now != shown) return;
                if (IsHidden(player)) return;
                UiPath.Add(player, json);
            });
        }

        private static void StartWatching()
        {
            if (_watch != null) return;
            _watch = Timers.Repeat(0.2f, Check);
        }

        private static readonly List<ulong> Gone = new List<ulong>();

        // Five times a second: hide on death, bring back once the player is alive and awake again.
        private static void Check()
        {
            Gone.Clear();
            foreach (KeyValuePair<ulong, PlayerWindows> pair in Players)
            {
                PlayerWindows p = pair.Value;
                BasePlayer player = p.Player;
                if (player == null || player.IsDestroyed || !player.IsConnected) { Gone.Add(pair.Key); continue; }
                if (!p.Hidden && player.IsDead())
                {
                    p.Hidden = true;
                    foreach (string name in p.Windows.Keys) UiPath.Destroy(player, name);
                }
                else if (p.Hidden && !player.IsDead() && !player.IsSleeping())
                {
                    p.Hidden = false;
                    // Copied first: a restore callback may show or close windows.
                    List<KeyValuePair<string, Kept>> windows = new List<KeyValuePair<string, Kept>>(p.Windows);
                    foreach (KeyValuePair<string, Kept> window in windows)
                    {
                        if (window.Value.Restore != null)
                        {
                            try { window.Value.Restore(player); }
                            catch (Exception ex) { Interface.Oxide.LogException($"[EZPZ] Restoring window {window.Key} after respawn failed", ex); }
                        }
                        else
                        {
                            UiPath.Add(player, window.Value.Json);
                        }
                    }
                }
            }
            foreach (ulong id in Gone)
            {
                Players.Remove(id);
                string prefix = id + "/";
                List<string> keys = null;
                foreach (string key in ShowCount.Keys) if (key.StartsWith(prefix, StringComparison.Ordinal)) (keys ??= new List<string>()).Add(key);
                if (keys != null) foreach (string key in keys) ShowCount.Remove(key);
            }
            if (ShowCount.Count > 50000) ShowCount.Clear();
        }
    }

    // Oxide's timer library, found once. Hosts without it get no timed features, and say so once.
    internal static class Timers
    {
        private static bool _warned;

        internal static object Once(float delay, Action callback) => Run(delay, 1, callback);

        internal static object Repeat(float delay, Action callback) => Run(delay, 0, callback);

        private static object Run(float delay, int reps, Action callback)
        {
            try
            {
                return Start(delay, reps, callback);
            }
            catch (Exception ex) when (ex is MissingMethodException || ex is TypeLoadException || ex is NullReferenceException)
            {
                if (!_warned)
                {
                    _warned = true;
                    Interface.Oxide.LogWarning("[EZPZ] This host has no timer library EZPZ can use, so HideOnDeath, RedrawOnce and toasts that close themselves are off.");
                }
                return null;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static object Start(float delay, int reps, Action callback)
        {
            Oxide.Core.Libraries.Timer timer = Interface.Oxide.GetLibrary<Oxide.Core.Libraries.Timer>();
            return reps == 1 ? timer.Once(delay, callback) : timer.Repeat(delay, reps, callback);
        }
    }
}
