// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Oxide.Core;
using Oxide.Core.Plugins;

namespace EZPZ.UI
{
    // Images from the web or from bytes, stored on the server the way the game stores its own (sign and
    // painting images), so windows show them with WithPNG. Each player downloads an image once.
    //
    //   EzImages.Load("https://example.com/logo.png", id => logoId = id);   // id is null if it failed
    //   ImageContainer.Create(window, anchor, offset).WithPNG(logoId);
    //
    //   EzImages.LoadGif("https://example.com/spin.gif", book => spinner = book);
    //   spinner.Play(player, "loading.icon");                                  // a RawImage named that
    public static class EzImages
    {
        // Limits: bytes per download, sides and frames of an animated image.
        public static int MaxBytes = 4 * 1024 * 1024;
        public static int MaxGifSide = 256;
        public static int MaxGifFrames = 48;

        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private static readonly Dictionary<string, string> Loaded = new Dictionary<string, string>();
        private static readonly Dictionary<string, EzFlipbook> LoadedGifs = new Dictionary<string, EzFlipbook>();

        // Calls waiting on a download already under way, so the same URL is fetched once at a time.
        private static readonly Dictionary<string, List<Action<string>>> Waiting = new Dictionary<string, List<Action<string>>>();
        private static readonly Dictionary<string, List<Action<EzFlipbook>>> WaitingGifs = new Dictionary<string, List<Action<EzFlipbook>>>();

        // A URL that failed isn't tried again for this long, so a dead link costs one try, not one per use.
        public static float RetryAfterSeconds = 300f;
        private static readonly Dictionary<string, int> FailedAt = new Dictionary<string, int>();

        private static bool _storeWarned;

        // Stores PNG or JPG bytes and returns the id for WithPNG. Main thread only.
        public static string Store(byte[] image)
        {
            if (image == null || image.Length == 0 || image.Length > MaxBytes) return null;
            bool png = ImageCodec.IsPng(image);
            if (!png && !ImageCodec.IsJpg(image)) return null;
            CommunityEntity owner = CommunityEntity.ServerInstance;
            if (owner?.net == null) return null;
            try
            {
                uint crc = StoreBytes(owner, image);
                return crc == 0 ? null : crc.ToString();
            }
            catch (Exception ex)
            {
                if (!_storeWarned) Interface.Oxide.LogWarning($"[EZPZ] Images can't be stored on this game build: {ex.Message}");
                _storeWarned = true;
                return null;
            }
        }

        // Downloads an image once and calls back on the main thread with its id, or null.
        public static void Load(string url, Action<string> done)
        {
            if (!MainThread.IsCurrent) { Interface.Oxide.NextTick(() => Load(url, done)); return; }
            if (string.IsNullOrEmpty(url)) { done?.Invoke(null); return; }
            if (Loaded.TryGetValue(url, out string known)) { done?.Invoke(known); return; }
            if (RecentlyFailed(url)) { done?.Invoke(null); return; }
            if (Waiting.TryGetValue(url, out List<Action<string>> waiting)) { waiting.Add(done); return; }
            Waiting[url] = new List<Action<string>> { done };
            Fetch(url, bytes =>
            {
                string id = bytes == null ? null : Store(bytes);
                if (id != null) Loaded[url] = id;
                else Failed(url);
                if (!Waiting.TryGetValue(url, out List<Action<string>> calls)) return;
                Waiting.Remove(url);
                foreach (Action<string> call in calls) Run(call, id);
            });
        }

        // Downloads an animated GIF once, splits it into frames, stores each, and calls back on the main
        // thread with a flipbook, or null.
        public static void LoadGif(string url, Action<EzFlipbook> done)
        {
            if (!MainThread.IsCurrent) { Interface.Oxide.NextTick(() => LoadGif(url, done)); return; }
            if (string.IsNullOrEmpty(url)) { done?.Invoke(null); return; }
            if (LoadedGifs.TryGetValue(url, out EzFlipbook known)) { done?.Invoke(known); return; }
            if (RecentlyFailed(url)) { done?.Invoke(null); return; }
            if (WaitingGifs.TryGetValue(url, out List<Action<EzFlipbook>> waiting)) { waiting.Add(done); return; }
            WaitingGifs[url] = new List<Action<EzFlipbook>> { done };
            Fetch(url, bytes => FromGif(bytes, book =>
            {
                if (book != null) LoadedGifs[url] = book;
                else Failed(url);
                if (!WaitingGifs.TryGetValue(url, out List<Action<EzFlipbook>> calls)) return;
                WaitingGifs.Remove(url);
                foreach (Action<EzFlipbook> call in calls) Run(call, book);
            }));
        }

        private static bool RecentlyFailed(string url)
        {
            if (!FailedAt.TryGetValue(url, out int at)) return false;
            if (unchecked(Environment.TickCount - at) < RetryAfterSeconds * 1000f) return true;
            FailedAt.Remove(url);
            return false;
        }

        private static void Failed(string url)
        {
            if (FailedAt.Count > 10000) FailedAt.Clear();
            FailedAt[url] = Environment.TickCount;
        }

        // One plugin's callback failing doesn't keep the others waiting on the same image from theirs.
        private static void Run<T>(Action<T> call, T result)
        {
            try { call?.Invoke(result); }
            catch (Exception ex) { Interface.Oxide.LogException("[EZPZ] An image callback failed", ex); }
        }

        // Splits GIF bytes into a flipbook. Decoding runs in the background; the callback is on the main thread.
        public static void FromGif(byte[] gif, Action<EzFlipbook> done)
        {
            if (!ImageCodec.IsGif(gif) || gif.Length > MaxBytes)
            {
                if (MainThread.IsCurrent) done?.Invoke(null);
                else Interface.Oxide.NextTick(() => done?.Invoke(null));
                return;
            }
            int maxSide = MaxGifSide, maxFrames = MaxGifFrames;
            Task.Run(() =>
            {
                List<byte[]> pngs = null;
                List<int> delays = null;
                try
                {
                    List<ImageCodec.Frame> frames = ImageCodec.DecodeGif(gif, maxFrames, maxSide, out int width, out int height);
                    if (frames != null)
                    {
                        pngs = new List<byte[]>(frames.Count);
                        delays = new List<int>(frames.Count);
                        foreach (ImageCodec.Frame frame in frames)
                        {
                            pngs.Add(ImageCodec.EncodePng(frame.Rgba, width, height));
                            delays.Add(frame.DelayMs);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Interface.Oxide.LogWarning($"[EZPZ] A GIF could not be read: {ex.Message}");
                    pngs = null;
                }
                Interface.Oxide.NextTick(() =>
                {
                    if (pngs == null) { done?.Invoke(null); return; }
                    List<string> ids = new List<string>(pngs.Count);
                    foreach (byte[] png in pngs)
                    {
                        string id = Store(png);
                        if (id == null) { done?.Invoke(null); return; }
                        ids.Add(id);
                    }
                    done?.Invoke(new EzFlipbook(ids, delays));
                });
            });
        }

        private static void Fetch(string url, Action<byte[]> done)
        {
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                done(null);
                return;
            }
            int maxBytes = MaxBytes;
            Task.Run(async () =>
            {
                byte[] bytes = null;
                try
                {
                    using (HttpResponseMessage response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                    {
                        long? length = response.Content.Headers.ContentLength;
                        if (response.IsSuccessStatusCode && (length == null || length <= maxBytes))
                        {
                            // Read with a cap: a reply that doesn't say its size stops at the limit, not at whatever it sends.
                            using (System.IO.Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                            using (System.IO.MemoryStream data = new System.IO.MemoryStream())
                            {
                                byte[] buffer = new byte[81920];
                                int read;
                                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                                {
                                    if (data.Length + read > maxBytes) { data.SetLength(0); break; }
                                    data.Write(buffer, 0, read);
                                }
                                if (data.Length > 0) bytes = data.ToArray();
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Interface.Oxide.LogWarning($"[EZPZ] Couldn't download {url}: {ex.Message}");
                }
                Interface.Oxide.NextTick(() => done(bytes));
            });
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        // Stored as png whatever the format: windows ask for png files (WithPNG), and the game finds a file by its
        // id and type. The client reads JPG bytes either way, the same as ImageLibrary relies on.
        private static uint StoreBytes(CommunityEntity owner, byte[] image)
            => FileStorage.server.StoreByCrc(owner.net.ID, FileStorage.Type.png, image);
    }

    // The frames of an animated image, stored on the server, played on a RawImage or Image by name.
    public sealed class EzFlipbook
    {
        public IReadOnlyList<string> Frames { get; }
        public IReadOnlyList<int> DelaysMs { get; }
        public float Seconds { get; }

        internal EzFlipbook(List<string> frames, List<int> delays)
        {
            Frames = frames;
            DelaysMs = delays;
            int total = 0;
            foreach (int d in delays) total += Math.Max(50, d);
            Seconds = total / 1000f;
        }

        // The first frame's id, to draw the element with before playing.
        public string First => Frames.Count > 0 ? Frames[0] : null;

        // Plays the frames on the named element (a RawImage drawn with WithPNG(First)) until stopped with
        // EzAnimate.Stop(player, name) or the element is destroyed; loops 0 plays forever. The frame timing
        // follows the GIF, at most 20 frames a second.
        public void Play(BasePlayer player, string name, int loops = 0, bool rawImage = true)
            => Play(null, player, name, loops, rawImage);

        // The same, tied to a plugin: playing stops when that plugin unloads, even if its UI stays.
        public void Play(Plugin owner, BasePlayer player, string name, int loops = 0, bool rawImage = true)
        {
            if (player == null || Frames.Count == 0) return;
            int[] starts = new int[Frames.Count + 1];
            for (int i = 0; i < Frames.Count; i++) starts[i + 1] = starts[i] + Math.Max(50, DelaysMs[i]);
            int total = starts[Frames.Count];
            int last = -1;
            Func<float, EzPatch[]> frame = t =>
            {
                // A counted run ends on its last frame.
                int ms = t >= 1f ? total - 1 : (int)(t * total) % total;
                int index = Array.BinarySearch(starts, ms);
                if (index < 0) index = ~index - 1;
                index = Math.Max(0, Math.Min(Frames.Count - 1, index));
                if (index == last) return null;
                last = index;
                return new[] { rawImage ? EzPatch.RawImagePng(name, Frames[index]) : EzPatch.ImagePng(name, Frames[index]) };
            };
            // Counted runs are cut to whole loops within EzAnimate.MaxSeconds; a single loop longer than that
            // plays at its own speed and stops at the cap.
            if (loops > 0) loops = Math.Max(1, Math.Min(loops, (int)(EzAnimate.MaxSeconds / Math.Max(0.05f, Seconds))));
            if (loops > 0)
            {
                float span = Seconds * loops, run = Math.Min(span, EzAnimate.MaxSeconds), scale = run / span;
                EzAnimate.Run(owner, player, name, run, t => { float p = t * scale; return frame(p >= 1f ? 1f : p * loops % 1f); }, EzAnimate.MaxFps);
            }
            else EzAnimate.Run(owner, player, name, Seconds, frame, EzAnimate.MaxFps, true);
        }
    }
}
