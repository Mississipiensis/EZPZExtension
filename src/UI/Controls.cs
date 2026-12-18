// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
#if FERRITE
using Ferrite;
#else
using UnityEngine;
#endif

namespace EZPZ.UI
{
    // The game's own UI sounds, played to one player.
    public static class EzSound
    {
        public const string Click = "assets/bundled/prefabs/fx/notice/item.select.fx.prefab";
        public const string Confirm = "assets/prefabs/locks/keypad/effects/lock.code.updated.prefab";
        public const string Denied = "assets/prefabs/locks/keypad/effects/lock.code.denied.prefab";
        public const string Unlock = "assets/prefabs/locks/keypad/effects/lock.code.unlock.prefab";
        public const string Notice = "assets/bundled/prefabs/fx/invite_notice.prefab";

        // Plays a sound effect for this player only.
        public static void Play(BasePlayer player, string effect)
        {
            if (player == null || string.IsNullOrEmpty(effect) || player.net?.connection == null) return;
            if (!MainThread.IsCurrent)
            {
                Oxide.Core.Interface.Oxide.NextTick(() => Play(player, effect));
                return;
            }
            Effect fx = new Effect(effect, player, 0u, Vector3.zero, Vector3.zero);
            EffectNetwork.Send(fx, player.net.connection);
        }
    }

    // Keeps a button from running again too soon for the same player, so a fast double click can't
    // buy or claim twice. Keyed by player and callback, so it holds even if the window is redrawn.
    internal static class ClickGuard
    {
        private static readonly Dictionary<string, int> Last = new Dictionary<string, int>();

        internal static void Prune(HashSet<ulong> connected) => PlayerKeys.Prune(Last, connected);

        internal static bool Allow(BasePlayer player, string key, float cooldown)
        {
            if (player == null) return false;
            string slot = player.EzId() + "/" + key;
            int now = Environment.TickCount;
            if (Last.TryGetValue(slot, out int last) && unchecked(now - last) < cooldown * 1000f) return false;
            // Players who leave are dropped by Prune; this only stops a runaway plugin.
            if (Last.Count > 200000) Last.Clear();
            Last[slot] = now;
            return true;
        }

        // Wraps a callback with a cooldown and a sound; returns it unchanged when neither is set.
        internal static Action<ConsoleSystem.Arg> Wrap(Action<ConsoleSystem.Arg> callback, string key, float cooldown, string sound)
        {
            if (cooldown <= 0f && string.IsNullOrEmpty(sound)) return callback;
            return arg =>
            {
                BasePlayer player = arg?.Connection?.player as BasePlayer;
                if (cooldown > 0f && !Allow(player, key, cooldown)) return;
                if (!string.IsNullOrEmpty(sound)) EzSound.Play(player, sound);
                callback(arg);
            };
        }
    }

    // A bar that fills from the left, changed in place with EzBar.Set.
    //
    //   EzBar.Create(hud, "hp", Anchor.FullStretch, Offset.zero, 0.8f, green);
    //   EzBar.Set(player, "hp", 0.55f);
    public static class EzBar
    {
        public static readonly Color Track = new Color(0f, 0f, 0f, 0.35f);

        // name is the bar's own name; its fill is "<name>.fill". value is 0 to 1.
        public static BaseContainer Create(BaseContainer parent, string name, Anchor anchor, Offset offset, float value, Color fill, Color? track = null)
        {
            ImageContainer bar = ImageContainer.Create(parent, anchor, offset).WithColor(track ?? Track);
            bar.WithName(name);
            ImageContainer.Create(bar, FillAnchor(value), Offset.zero).WithColor(fill).WithName(name + ".fill");
            return bar;
        }

        // Moves the fill to value (0 to 1), and recolors it when a color is given.
        public static bool Set(BasePlayer player, string name, float value, Color? fill = null)
        {
            EzPatch patch = EzPatch.Element(name + ".fill").WithRect(FillAnchor(value), Offset.zero);
            if (fill.HasValue) patch.WithImageColor(fill.Value);
            return EzUI.Update(player, patch);
        }

        // The same, eased over a short time.
        public static void Slide(BasePlayer player, string name, float from, float to, float seconds = 0.25f)
            => EzAnimate.Run(player, name + ".fill", seconds, t => new[] { EzPatch.Rect(name + ".fill", FillAnchor(from + (to - from) * EzAnimate.Eased(t, Ease.Out)), Offset.zero) });

        private static Anchor FillAnchor(float value) => new Anchor(0f, 0f, Math.Max(0f, Math.Min(1f, value)), 1f);
    }

    // A yes or no question in a small window. The window closes on either answer.
    //
    //   EzDialog.Confirm(player, _callbacks, "Disband clan?", "This cannot be undone.", p => Disband(p));
    public static class EzDialog
    {
        public const string Name = "ezpz.dialog";

        public static bool Confirm(BasePlayer player, CommandCallbackHandler callbacks, string title, string message, Action<BasePlayer> onYes,
            Action<BasePlayer> onNo = null, string yes = "Yes", string no = "No", Color? yesColor = null)
        {
            if (player == null || callbacks == null) return false;
            ImageContainer dim = ImageContainer.Create(Name, Layer.Overall, Anchor.FullStretch, Offset.zero).WithColor(new Color(0f, 0f, 0f, 0.6f));
            dim.DestroyExisting().NeedsCursor();
            dim.WithFade(EzFade.Quick);
            ImageContainer box = ImageContainer.Create(dim, Anchor.Center, new Offset(-180f, -80f, 180f, 80f)).WithStyle(EzStyle.Background);
            TextContainer.Create(box, Anchor.TopStretch, new Offset(16f, -44f, -16f, -12f))
                .WithText(title).WithSize(18).WithAlignment(TextAnchor.MiddleLeft).WithColor(Color.White);
            TextContainer.Create(box, Anchor.FullStretch, new Offset(16f, 52f, -16f, -48f))
                .WithText(message ?? string.Empty).WithSize(14).WithAlignment(TextAnchor.UpperLeft).WithColor(new Color(1f, 1f, 1f, 0.8f)).SplitLines();
            string id = player.UserIDString + ".dialog";
            ButtonContainer.Create(box, Anchor.BottomRight, new Offset(-176f, 12f, -96f, 42f)).WithStyle(EzStyle.Button)
                .WithCallback(callbacks, arg => Answer(arg, onNo, dim), id + ".no", 0.5f, EzSound.Click)
                .WithChildren(b => TextContainer.Create(b, Anchor.FullStretch, Offset.zero).WithText(no).WithAlignment(TextAnchor.MiddleCenter));
            ButtonContainer yesButton = ButtonContainer.Create(box, Anchor.BottomRight, new Offset(-88f, 12f, -12f, 42f)).WithStyle(EzStyle.Button)
                .WithCallback(callbacks, arg => Answer(arg, onYes, dim), id + ".yes", 0.5f, EzSound.Confirm);
            if (yesColor.HasValue) yesButton.WithColor(yesColor.Value);
            TextContainer.Create(yesButton, Anchor.FullStretch, Offset.zero).WithText(yes).WithAlignment(TextAnchor.MiddleCenter);
            return EzUI.Show(player, dim);
        }

        // Closes every part by name, so each one plays its own fade out.
        private static void Answer(ConsoleSystem.Arg arg, Action<BasePlayer> answer, BaseContainer window)
        {
            BasePlayer player = arg?.Connection?.player as BasePlayer;
            if (player == null) return;
            EzUI.DestroyAll(player, window);
            answer?.Invoke(player);
        }
    }

    public static class EzSlot
    {
        // A slot in the game's style: the faint square, the item icon, the amount in the bottom right and,
        // when condition is 0 to 1, the green condition bar down the left side.
        public static ImageContainer Create(BaseContainer parent, Anchor anchor, Offset offset, int itemId, ulong skinId = 0UL, int amount = 1, float condition = -1f)
        {
            ImageContainer slot = ImageContainer.Create(parent, anchor, offset).WithStyle(EzStyle.BeltSlot);
            if (itemId != 0) ImageContainer.Create(slot, Anchor.FullStretch, new Offset(4f, 4f, -4f, -4f)).WithIcon(itemId, skinId);
            if (condition >= 0f)
            {
                ImageContainer.Create(slot, Anchor.LeftStretch, new Offset(1f, 1f, 4f, -1f)).WithColor(new Color(0f, 0f, 0f, 0.4f))
                    .WithChildren(track => ImageContainer.Create(track, new Anchor(0f, 0f, 1f, Math.Max(0f, Math.Min(1f, condition))), Offset.zero).WithColor(EzStyle.BeltSlotGreen));
            }
            if (amount > 1)
                TextContainer.Create(slot, Anchor.FullStretch, new Offset(0f, 2f, -4f, 0f)).WithText("x" + amount).WithStyle(EzStyle.BeltSlotText);
            return slot;
        }
    }
}
