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

        internal static bool IsHidden(BasePlayer player) => player != null && Players.TryGetValue(player.EzId(), out PlayerWindows p) && p.Hidden;

        // A window marked HideOnDeath was shown (or held back because the player is dead).
        internal static void Keep(BasePlayer player, BaseContainer root, string json)
        {
            if (!Players.TryGetValue(player.EzId(), out PlayerWindows p))
                Players[player.EzId()] = p = new PlayerWindows { Player = player, Hidden = player.IsDead() };
            p.Player = player;
            p.Windows[root.Name] = new Kept { Json = json, Restore = root.OnRestore };
            StartWatching();
        }

        internal static void Forget(BasePlayer player, string name)
        {
            if (player == null) return;
            // Also when the window isn't HideOnDeath: this cancels a pending RedrawOnce. Counted on rather
            // than removed, so a window shown again within the delay never matches the old redraw.
            Bump(player, name);
            AutoRedraw.Forget(player, name);
            if (Players.Count == 0) return;
            ulong id = player.EzId();
            if (!Players.TryGetValue(id, out PlayerWindows p)) return;
            p.Windows.Remove(name);
            if (p.Windows.Count == 0) Players.Remove(id);
        }

        // The window was shown or sent again without a redraw of its own, so a pending redraw of the
        // older copy is skipped. Costs nothing while no redraw is pending.
        internal static void Bump(BasePlayer player, string name)
        {
            if (ShowCount.Count == 0 || player == null) return;
            string key = player.EzId() + "/" + name;
            if (ShowCount.TryGetValue(key, out int count)) ShowCount[key] = count + 1;
        }

        internal static void Prune(HashSet<ulong> connected)
        {
            if (_checking) return;
            PlayerKeys.Prune(ShowCount, connected);
            PlayerKeys.Prune(Players, connected);
        }

        internal static void Shown(BasePlayer player, BaseContainer root, string json)
        {
            string key = player.EzId() + "/" + root.Name;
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
        private static bool _checking;

        // Five times a second: hide on death, bring back once the player is alive and awake again.
        private static void Check()
        {
            _checking = true;
            // Nothing may leave the timer callback: Oxide stops a repeating timer that throws, and
            // HideOnDeath would then be off until the server restarts.
            try { CheckAll(); }
            catch (Exception ex) { Interface.Oxide.LogException("[EZPZ] Checking HideOnDeath windows failed", ex); }
            finally { _checking = false; }
        }

        // Reused each check. A restore callback or an OnDestroyUI hook may show or close windows,
        // which changes Players while it is being walked, so the walk goes over this copy.
        private static readonly List<KeyValuePair<ulong, PlayerWindows>> Snapshot = new List<KeyValuePair<ulong, PlayerWindows>>();

        private static void CheckAll()
        {
            Gone.Clear();
            Snapshot.Clear();
            Snapshot.AddRange(Players);
            try
            {
                foreach (KeyValuePair<ulong, PlayerWindows> pair in Snapshot)
                {
                    try { CheckOne(pair.Key, pair.Value); }
                    catch (Exception ex) { Interface.Oxide.LogException($"[EZPZ] Checking HideOnDeath windows for {pair.Key} failed", ex); }
                }
            }
            finally { Snapshot.Clear(); }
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

        private static void CheckOne(ulong id, PlayerWindows p)
        {
            BasePlayer player = p.Player;
            if (player == null || player.IsDestroyed || !player.IsConnected) { Gone.Add(id); return; }
            if (!p.Hidden && player.IsDead())
            {
                p.Hidden = true;
                // Copied first: an OnDestroyUI hook may close windows through EzUI.
                foreach (string name in new List<string>(p.Windows.Keys)) UiPath.Destroy(player, name);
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
    }

    // The windows each player has open, so closing one also stops the animations and countdowns
    // running on its parts. A window is kept until it is closed through EzUI, shown again under the
    // same name, or the player leaves.
    internal static class OpenWindows
    {
        private static readonly Dictionary<ulong, Dictionary<string, BaseContainer>> ByPlayer = new Dictionary<ulong, Dictionary<string, BaseContainer>>();

        internal static void Shown(BasePlayer player, BaseContainer root)
        {
            if (root.Elements == null || root.Elements.Count < 2) return;
            if (!ByPlayer.TryGetValue(player.EzId(), out Dictionary<string, BaseContainer> open))
                ByPlayer[player.EzId()] = open = new Dictionary<string, BaseContainer>();
            open[root.Name] = root;
        }

        internal static void Closed(BasePlayer player, string name)
        {
            if (!ByPlayer.TryGetValue(player.EzId(), out Dictionary<string, BaseContainer> open) || !open.TryGetValue(name, out BaseContainer root)) return;
            open.Remove(name);
            if (open.Count == 0) ByPlayer.Remove(player.EzId());
            bool anims = EzAnimate.Count(player) > 0;
            bool counts = EzCountdown.AnyFor(player);
            if (!anims && !counts) return;
            if (anims)
                foreach (BaseContainer element in root.Elements)
                    if (element != root && !string.IsNullOrEmpty(element.Name)) EzAnimate.Stop(player, element.Name);
            if (counts) EzCountdown.StopWithin(player, root.Elements);
        }

        internal static void Prune(HashSet<ulong> connected) => PlayerKeys.Prune(ByPlayer, connected);
    }

    // Drops what EZPZ keeps for players who have left. Keys are a Steam ID, or "<Steam ID>/<name>".
    // CommandCallbackHandler.Prune runs this about once a minute, on every host.
    internal static class PlayerKeys
    {
        internal static void Prune<T>(Dictionary<ulong, T> map, HashSet<ulong> connected)
        {
            if (map.Count == 0) return;
            List<ulong> gone = null;
            foreach (ulong id in map.Keys)
                if (!connected.Contains(id)) (gone ??= new List<ulong>()).Add(id);
            if (gone != null) foreach (ulong id in gone) map.Remove(id);
        }

        internal static void Prune<T>(Dictionary<string, T> map, HashSet<ulong> connected)
        {
            if (map.Count == 0) return;
            List<string> gone = null;
            foreach (string key in map.Keys)
                if (!IsConnected(key, connected)) (gone ??= new List<string>()).Add(key);
            if (gone != null) foreach (string key in gone) map.Remove(key);
        }

        internal static void Prune(HashSet<string> set, HashSet<ulong> connected)
        {
            if (set.Count > 0) set.RemoveWhere(key => !IsConnected(key, connected));
        }

        private static bool IsConnected(string key, HashSet<ulong> connected)
        {
            int slash = key.IndexOf('/');
            return ulong.TryParse(slash < 0 ? key : key.Substring(0, slash), out ulong id) && connected.Contains(id);
        }

        // Everything per player, in one pass.
        internal static void PruneAll(HashSet<ulong> connected)
        {
            Lifecycle.Prune(connected);
            EzTabs.Prune(connected);
            EzInputs.Prune(connected);
            EzCountdown.Prune(connected);
            ClickGuard.Prune(connected);
            EzToast.Prune(connected);
            EzAnimate.Prune(connected);
            EzVitals.Prune(connected);
            UiDebug.Prune(connected);
            OpenWindows.Prune(connected);
            AutoRedraw.Prune(connected);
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
