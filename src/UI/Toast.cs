// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System.Collections.Generic;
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
    // The game's own toast styles, in the game's order.
    public enum NativeToast
    {
        Blue = 0,
        Red = 1,
        BlueLong = 2,
        BlueShort = 3,
        ServerEvent = 4,
        Error = 5,
    }

    // The game's toasts: the banner above the belt with an icon and a short message in capitals.
    //
    //   EzToast.Native(player, "Saved");                                  // the game's own, as is
    //   EzToast.Show(player, "Not enough scrap", NativeToast.Red);        // the same toast drawn as UI
    //   EzToast.Show(player, "Clan invite sent", new Color("8BCB3A", 0.902f), new Color("E8F5D5", 1f));
    //
    // Show draws the game's toast with the game's own values: its position, tiled background, sizes,
    // margins, font, capitals, colors per style, times on screen and fade, and a width worked out from
    // the font's own letter widths the way the game sizes it. Only the colors can be changed.
    public static class EzToast
    {
        public const string Name = "ezpz.toast";

        // The game's toast colors: background, then text and icon.
        public static readonly Color BlueBackground = new Color(0.1216f, 0.4196f, 0.6275f, 0.902f);
        public static readonly Color BlueText = new Color(0.5098f, 0.7765f, 0.9608f, 1f);
        public static readonly Color RedBackground = new Color(0.698f, 0.2235f, 0.1451f, 0.902f);
        public static readonly Color RedText = new Color(0.9725f, 0.8314f, 0.8078f, 1f);

        // The icons: an "i" in a circle for the blue styles, a "!" in a triangle for the red ones. The game
        // draws them from a licensed icon font that UI can't use, so they are built from the game's own
        // white circle and triangle sprites with the mark cut out in the background color, at the
        // game's icon size. Pass a sprite path instead to show any other icon.
        public const string InfoIcon = "info";
        public const string WarningIcon = "warning";

        // Shows the game's own toast, with its own look, sound and timing.
        public static void Native(BasePlayer player, string text, NativeToast style = NativeToast.Blue)
        {
            if (player == null || player.net?.connection == null || string.IsNullOrEmpty(text)) return;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Native(player, text, style));
                return;
            }
            // The command the game itself sends for its toasts; an empty token shows the text as written.
            player.SendConsoleCommand("gametip.showtoast_translated", (int)style, string.Empty, text, false);
        }

        // The game's toast in one of its own styles, drawn as UI.
        public static bool Show(BasePlayer player, string text, NativeToast style = NativeToast.Blue)
        {
            bool red = style == NativeToast.Red || style == NativeToast.ServerEvent || style == NativeToast.Error;
            return Show(player, text, red ? RedBackground : BlueBackground, red ? RedText : BlueText, SecondsOf(style), red ? WarningIcon : InfoIcon, style == NativeToast.Error ? 0.1f : 1f);
        }

        // The game's toast in any colors. icon null uses the info icon; "" shows none. A new toast
        // replaces the one showing.
        public static bool Show(BasePlayer player, string text, Color background, Color textColor, float seconds = 3f, string icon = null, float fadeOut = 1f)
        {
            if (player == null || string.IsNullOrEmpty(text)) return false;
            // A bad time from a config falls back to the defaults, so the toast still goes away.
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) seconds = 3f;
            if (float.IsNaN(fadeOut) || float.IsInfinity(fadeOut) || fadeOut < 0f) fadeOut = 1f;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Show(player, text, background, textColor, seconds, icon, fadeOut));
                return true;
            }
            string upper = text.ToUpperInvariant();
            float width = WidthOf(upper);
            // Hung from the bottom center, 16 in from the edge, centered 138 up, 41.58 tall.
            ImageContainer toast = ImageContainer.Create(Name, Layer.Overlay, Anchor.BottomCenter, new Offset(-width / 2f, 117.21f, width / 2f, 158.79f))
                .WithColor(background)
                .WithSprite(Sprites.Background_Tile_Game)
                .WithImageType(Image.Type.Tiled);
            toast.DestroyExisting();
            toast.WithFade(new EzFade(0.2f, fadeOut, fadeOut));
            icon ??= InfoIcon;
            if (icon == InfoIcon || icon == WarningIcon)
            {
                bool triangle = icon == WarningIcon;
                // The game's icon box: the info circle is 29.4 by 30.5, the triangle 34.7 by 30.5.
                float w = triangle ? 34.7f : 29.4f, h = triangle ? 30.5f : 29.4f;
                ImageContainer shape = ImageContainer.Create(toast, Anchor.CenterLeft, new Offset(15f, -h / 2f, 15f + w, h / 2f))
                    .WithSprite(triangle ? Sprites.Triangle_White : Sprites.Circle_White)
                    .WithColor(textColor);
                // The mark, in the background color so it reads as cut out; a triangle's middle sits low.
                TextContainer.Create(shape, Anchor.FullStretch, triangle ? new Offset(0f, -4f, 0f, -1f) : Offset.zero)
                    .WithText(triangle ? "!" : "i")
                    .WithFont(Font.RobotoCondensedBold)
                    .WithSize(triangle ? 17 : 19)
                    .WithColor(new Color(background.R, background.G, background.B, 1f))
                    .WithAlignment(TextAnchor.MiddleCenter)
                    .WithWrapMode(VerticalWrapMode.Overflow);
            }
            else if (icon.Length > 0)
            {
                ImageContainer.Create(toast, Anchor.CenterLeft, new Offset(15f, -14.7f, 44.4f, 14.7f)).WithSprite(icon).WithColor(textColor);
            }
            // The text starts after the 15 padding, the 29 icon box and the text's own 15 margin.
            TextContainer.Create(toast, Anchor.FullStretch, new Offset(59f, 0f, -65f, 0f))
                .WithText(upper)
                .WithFont(Font.RobotoCondensedBold)
                .WithSize(TextSize)
                .WithColor(textColor)
                .WithAlignment(TextAnchor.MiddleLeft)
                .WithWrapMode(VerticalWrapMode.Overflow);
            // Never over the death screen: a toast that comes during it is dropped, and one showing when
            // the player dies is taken down and not brought back.
            if (player.IsDead()) return false;
            toast.HideOnDeath(_ => { });
            if (!EzUI.Show(player, toast)) return false;

            int id = ++_shown;
            Current[player.EzId()] = id;
            Timers.Once(seconds, () =>
            {
                // Only the toast still showing goes away; a newer one keeps its own time.
                if (!Current.TryGetValue(player.EzId(), out int showing) || showing != id) return;
                Current.Remove(player.EzId());
                if (player == null || !player.IsConnected) { Queues.Remove(player?.EzId() ?? 0UL); return; }
                EzUI.DestroyAll(player, toast);
                // The next queued toast waits for this one's fade out.
                if (Queues.ContainsKey(player.EzId())) Timers.Once(fadeOut, () => Next(player));
            });
            return true;
        }

        // Shows the toast after the ones already queued for the player, instead of replacing the one
        // showing. At most MaxQueued wait; more are dropped.
        public static void Queue(BasePlayer player, string text, NativeToast style = NativeToast.Blue)
        {
            bool red = style == NativeToast.Red || style == NativeToast.ServerEvent || style == NativeToast.Error;
            Queue(player, text, red ? RedBackground : BlueBackground, red ? RedText : BlueText, SecondsOf(style), red ? WarningIcon : InfoIcon, style == NativeToast.Error ? 0.1f : 1f);
        }

        public static void Queue(BasePlayer player, string text, Color background, Color textColor, float seconds = 3f, string icon = null, float fadeOut = 1f)
        {
            if (player == null || string.IsNullOrEmpty(text)) return;
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f) seconds = 3f;
            if (float.IsNaN(fadeOut) || float.IsInfinity(fadeOut) || fadeOut < 0f) fadeOut = 1f;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Queue(player, text, background, textColor, seconds, icon, fadeOut));
                return;
            }
            if (!Current.ContainsKey(player.EzId()))
            {
                Show(player, text, background, textColor, seconds, icon, fadeOut);
                return;
            }
            if (!Queues.TryGetValue(player.EzId(), out Queue<System.Func<bool>> waiting)) Queues[player.EzId()] = waiting = new Queue<System.Func<bool>>();
            if (waiting.Count < MaxQueued) waiting.Enqueue(() => Show(player, text, background, textColor, seconds, icon, fadeOut));
        }

        internal static void Prune(HashSet<ulong> connected)
        {
            PlayerKeys.Prune(Queues, connected);
            PlayerKeys.Prune(Current, connected);
        }

        public const int MaxQueued = 8;

        private static readonly Dictionary<ulong, Queue<System.Func<bool>>> Queues = new Dictionary<ulong, Queue<System.Func<bool>>>();

        private static void Next(BasePlayer player)
        {
            if (player == null || Current.ContainsKey(player.EzId()) || !Queues.TryGetValue(player.EzId(), out Queue<System.Func<bool>> waiting)) return;
            if (waiting.Count == 0 || !player.IsConnected) { Queues.Remove(player.EzId()); return; }
            // A toast that can't show (the player died, or a plugin blocked it) makes way for the next.
            while (waiting.Count > 0 && !waiting.Dequeue()()) { }
            if (waiting.Count == 0) Queues.Remove(player.EzId());
        }

        // The game draws the toast text at 15 with TextMesh Pro; the UI text that CUI uses renders
        // about a quarter larger at the same size, so 12 matches it on screen.
        public static int TextSize = 12;

        private static int _shown;
        private static readonly Dictionary<ulong, int> Current = new Dictionary<ulong, int>();

        private static float SecondsOf(NativeToast style)
        {
            switch (style)
            {
                case NativeToast.BlueLong: return 6f;
                case NativeToast.BlueShort: return 1f;
                case NativeToast.Error: return 5f;
                default: return 3f;
            }
        }

        // The toast's width as the game lays it out: 15 padding, the 29 icon box, the text with its
        // 15 and 59 margins (at least 100, at most 800), and 6 padding.
        internal static float WidthOf(string upper)
        {
            float text = 0f;
            foreach (char c in upper)
                text += (c >= ' ' && c <= '~' ? Advances[c - ' '] : Advances['M' - ' ']) * 0.15f;
            float box = text + 15f + 59f;
            if (box < 100f) box = 100f;
            if (box > 800f) box = 800f;
            return (float)System.Math.Round(15f + 29f + box + 6f);
        }

        // Roboto Condensed Bold advances for ASCII 32 to 126, in font units at point size 100.
        private static readonly float[] Advances =
        {
            23.046875f, 26.03125f, 32.03125f, 52.734375f, 50.59375f, 63.875f, 57.90625f, 16.109375f, 32.328125f, 32.328125f, 45.40625f, 47.515625f,
            24.5625f, 36.328125f, 29.109375f, 33.109375f, 50.59375f, 50.59375f, 50.59375f, 50.59375f, 50.59375f, 50.59375f, 50.59375f, 50.59375f,
            50.59375f, 50.59375f, 27.4375f, 25.484375f, 44.671875f, 50.296875f, 45.40625f, 44.828125f, 76.609375f, 59.71875f, 56.109375f, 57.03125f,
            56.5f, 49.078125f, 47.5625f, 58.5f, 61.375f, 27.046875f, 49.03125f, 55.328125f, 47.859375f, 75.828125f, 61.234375f, 60.359375f,
            56.890625f, 60.359375f, 55.375f, 54f, 54.296875f, 57.125f, 57.8125f, 74.90625f, 55.953125f, 54.25f, 53.03125f, 26.375f,
            38.140625f, 26.375f, 39.0625f, 39.984375f, 33.109375f, 47.078125f, 49.515625f, 46f, 49.5625f, 47.859375f, 32.765625f, 50.296875f,
            49.21875f, 25.203125f, 24.5625f, 47.859375f, 25.203125f, 74.171875f, 49.21875f, 49.75f, 49.515625f, 49.703125f, 33.15625f, 45.40625f,
            30.71875f, 49.21875f, 44.921875f, 63.28125f, 45.265625f, 44.625f, 45.265625f, 29.78125f, 25.34375f, 29.78125f, 55.71875f,
        };
    }
}
