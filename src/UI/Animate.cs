// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Oxide.Core;
using Oxide.Core.Plugins;

namespace EZPZ.UI
{
    public enum Ease { Linear, Out, InOut }

    // Animation by in-place updates: the server sends a small patch several times a second, changing a
    // position, size, rotation or color. Smooth enough for short effects on a few elements; every frame
    // is a message to the player, so frame rates, lengths and counts are capped.
    //
    //   EzAnimate.Move(player, "toast", Anchor.BottomCenter, hidden, shown, 0.3f, Ease.Out);   // slide in
    //   EzAnimate.Pulse(player, "alert.dot", Color.White, Red, 0.8f);                        // until stopped
    //   EzAnimate.Spin(player, "loading", Anchor.Center, box, 1f);                           // until stopped
    //   EzAnimate.Stop(player, "loading");
    public static class EzAnimate
    {
        // Frames per second are 1 to MaxFps; one-off animations last at most MaxSeconds; each player
        // runs at most MaxPerPlayer at once (a new one replaces the oldest).
        public const int MaxFps = 20;
        public const float MaxSeconds = 30f;
        public const int MaxPerPlayer = 8;

        private sealed class Running
        {
            public BasePlayer Player;
            public string Id;
            public Func<float, EzPatch[]> Frame;
            public Plugin Owner;
            public float Seconds, Interval;
            public double Started, LastSent = -1;
            public bool Loop;
        }

        private static readonly Dictionary<ulong, List<Running>> Active = new Dictionary<ulong, List<Running>>();
        private static object _ticker;
        // Seconds since the ticker started, kept as a double so it stays exact over weeks of uptime.
        private static double _now;

        // True while Tick walks the list: a frame that starts or stops animations has it done next frame.
        private static bool _ticking;

        // Runs any animation: frame(t) returns the patches for t, from 0 to 1 (looping animations start
        // over at 1). id names it, so running another with the same id replaces it and Stop ends it.
        public static void Run(BasePlayer player, string id, float seconds, Func<float, EzPatch[]> frame, int fps = 15, bool loop = false)
            => Run(null, player, id, seconds, frame, fps, loop);

        // The same, tied to a plugin: the animation stops when that plugin unloads, even if its UI stays.
        public static void Run(Plugin owner, BasePlayer player, string id, float seconds, Func<float, EzPatch[]> frame, int fps = 15, bool loop = false)
        {
            if (player == null || frame == null || string.IsNullOrEmpty(id) || !(seconds > 0f) || float.IsInfinity(seconds)) return;
            if (!MainThread.IsCurrent || _ticking)
            {
                Interface.Oxide.NextTick(() => Run(owner, player, id, seconds, frame, fps, loop));
                return;
            }
            fps = Math.Max(1, Math.Min(MaxFps, fps));
            if (!loop) seconds = Math.Min(seconds, MaxSeconds);
            if (!Active.TryGetValue(player.EzId(), out List<Running> list)) Active[player.EzId()] = list = new List<Running>();
            list.RemoveAll(r => r.Id == id);
            if (list.Count >= MaxPerPlayer) list.RemoveAt(0);
            list.Add(new Running { Player = player, Id = id, Frame = frame, Owner = owner, Seconds = seconds, Interval = 1f / fps, Started = _now, Loop = loop });
            _ticker ??= Timers.Repeat(1f / MaxFps, Tick);
        }

        public static void Stop(BasePlayer player, string id)
        {
            if (player == null) return;
            if (!MainThread.IsCurrent || _ticking)
            {
                Interface.Oxide.NextTick(() => Stop(player, id));
                return;
            }
            if (Active.TryGetValue(player.EzId(), out List<Running> list)) list.RemoveAll(r => r.Id == id);
        }

        public static void StopAll(BasePlayer player)
        {
            if (player == null) return;
            if (!MainThread.IsCurrent || _ticking)
            {
                Interface.Oxide.NextTick(() => StopAll(player));
                return;
            }
            Active.Remove(player.EzId());
        }

        internal static void Prune(HashSet<ulong> connected)
        {
            if (!_ticking) PlayerKeys.Prune(Active, connected);
        }

        internal static int Count(BasePlayer player) => player != null && Active.TryGetValue(player.EzId(), out List<Running> list) ? list.Count : 0;

        public static bool IsRunning(BasePlayer player, string id)
            => player != null && Active.TryGetValue(player.EzId(), out List<Running> list) && list.Exists(r => r.Id == id);

        // Moves (or resizes) an element from one offset to another.
        public static void Move(BasePlayer player, string name, Anchor anchor, Offset from, Offset to, float seconds, Ease ease = Ease.Out, int fps = 15)
            => Run(player, name, seconds, t => new[] { EzPatch.Rect(name, anchor, Lerp(from, to, Eased(t, ease))) }, fps);

        // Changes an image's color from one to another.
        public static void ImageColor(BasePlayer player, string name, Color from, Color to, float seconds, Ease ease = Ease.Linear, int fps = 15)
            => Run(player, name, seconds, t => new[] { EzPatch.ImageColor(name, Lerp(from, to, Eased(t, ease))) }, fps);

        // Changes a text's color from one to another.
        public static void TextColor(BasePlayer player, string name, Color from, Color to, float seconds, Ease ease = Ease.Linear, int fps = 15)
            => Run(player, name, seconds, t => new[] { EzPatch.TextColor(name, Lerp(from, to, Eased(t, ease))) }, fps);

        // Swings an image's color between two colors, once every period, until stopped (or for loops periods).
        public static void Pulse(BasePlayer player, string name, Color a, Color b, float period, int loops = 0, int fps = 12)
            => Pulse(null, player, name, a, b, period, loops, fps);

        public static void Pulse(Plugin owner, BasePlayer player, string name, Color a, Color b, float period, int loops = 0, int fps = 12)
        {
            if (loops > 0) Run(owner, player, name, period * loops, t => new[] { EzPatch.ImageColor(name, Lerp(a, b, Wave(t * loops))) }, fps);
            else Run(owner, player, name, period, t => new[] { EzPatch.ImageColor(name, Lerp(a, b, Wave(t))) }, fps, true);
        }

        // Turns an element round once every period until stopped, such as a loading icon.
        public static void Spin(BasePlayer player, string name, Anchor anchor, Offset box, float period, bool clockwise = true, int fps = 15)
            => Spin(null, player, name, anchor, box, period, clockwise, fps);

        public static void Spin(Plugin owner, BasePlayer player, string name, Anchor anchor, Offset box, float period, bool clockwise = true, int fps = 15)
            => Run(owner, player, name, period, t => new[] { EzPatch.Rect(name, anchor, box, (clockwise ? -360f : 360f) * t) }, fps, true);

        private static void Tick()
        {
            _now += 1.0 / MaxFps;
            _ticking = true;
            try { TickAll(); }
            finally { _ticking = false; }
        }

        private static void TickAll()
        {
            List<ulong> empty = null;
            foreach (KeyValuePair<ulong, List<Running>> pair in Active)
            {
                List<Running> list = pair.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    Running r = list[i];
                    // A tied animation whose plugin unloaded goes, so it doesn't keep its old code running.
                    if (r.Player == null || !r.Player.IsConnected || (r.Owner != null && !r.Owner.IsLoaded)) { list.RemoveAt(i); continue; }
                    double elapsed = _now - r.Started;
                    bool finished = !r.Loop && elapsed >= r.Seconds;
                    if (!finished && r.LastSent >= 0 && _now - r.LastSent < r.Interval - 0.001) continue;
                    float t = (float)(r.Loop ? elapsed / r.Seconds % 1.0 : Math.Min(1.0, elapsed / r.Seconds));
                    r.LastSent = _now;
                    try
                    {
                        EzPatch[] patches = r.Frame(t);
                        if (patches != null && patches.Length > 0) EzUI.Update(r.Player, patches);
                    }
                    catch (Exception ex)
                    {
                        Interface.Oxide.LogException($"[EZPZ] Animation {r.Id} failed", ex);
                        finished = true;
                    }
                    if (finished) list.RemoveAt(i);
                }
                if (list.Count == 0) (empty ??= new List<ulong>()).Add(pair.Key);
            }
            if (empty != null) foreach (ulong id in empty) Active.Remove(id);
            // Nothing running holds an old start time, so the clock can start over.
            if (Active.Count == 0) _now = 0;
        }

        public static float Eased(float t, Ease ease)
        {
            switch (ease)
            {
                case Ease.Out: return 1f - (1f - t) * (1f - t);
                case Ease.InOut: return t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
                default: return t;
            }
        }

        private static float Wave(float t) => 0.5f - 0.5f * (float)Math.Cos(t * 2.0 * Math.PI);

        public static Offset Lerp(Offset a, Offset b, float t)
            => new Offset(a.Min.x + (b.Min.x - a.Min.x) * t, a.Min.y + (b.Min.y - a.Min.y) * t, a.Max.x + (b.Max.x - a.Max.x) * t, a.Max.y + (b.Max.y - a.Max.y) * t);

        public static Color Lerp(Color a, Color b, float t)
            => new Color(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
    }
}
