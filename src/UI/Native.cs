// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Oxide.Core;
using ProtoBuf;

namespace EZPZ.UI
{
    // One entry in the game's own vitals list, the column of status bars above the health bar
    // (where "Building Privilege" shows). The game draws it, so it looks native on every screen.
    public class EzVital
    {
        public string Left = string.Empty;
        public string Right = string.Empty;
        public Color Background = new Color(0.25f, 0.25f, 0.25f, 0.8f);
        public Color LeftColor = Color.White;
        public Color RightColor = Color.White;
        public Color IconColor = Color.White;
        // A server image id, as EzImages.Store or EzImages.Load return. The game's vitals can't show sprite paths.
        public string Icon;
        public bool Active = true;
        // Seconds for the client to count down in Right, which then needs a {timeleft:...} token such
        // as "{timeleft:mm\\:ss}". It is only shown; nothing happens at zero.
        public int TimeLeft;
    }

    // The game's custom vitals, per player. Every plugin's entries share the player's one list, each
    // under its own key, and the whole list is sent on every change because the game replaces it.
    //
    //   EzVitals.Set(player, "raidblock", new EzVital { Left = "RAID BLOCKED", Right = "{timeleft:mm\\:ss}", TimeLeft = 300, Background = red });
    //   EzVitals.Remove(player, "raidblock");
    public static class EzVitals
    {
        public const int MaxPerPlayer = 16;

        internal static void Prune(HashSet<ulong> connected) => PlayerKeys.Prune(Shown, connected);

        private static readonly Dictionary<ulong, List<KeyValuePair<string, EzVital>>> Shown = new Dictionary<ulong, List<KeyValuePair<string, EzVital>>>();

        // Adds or replaces the entry under key. Returns false when the player can't be sent to.
        public static bool Set(BasePlayer player, string key, EzVital vital)
        {
            if (player == null || string.IsNullOrEmpty(key) || vital == null) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Set(player, key, vital));
                return true;
            }
            if (!Shown.TryGetValue(player.EzId(), out List<KeyValuePair<string, EzVital>> list))
                Shown[player.EzId()] = list = new List<KeyValuePair<string, EzVital>>();
            int at = list.FindIndex(p => p.Key == key);
            if (at >= 0) list[at] = new KeyValuePair<string, EzVital>(key, vital);
            else if (list.Count < MaxPerPlayer) list.Add(new KeyValuePair<string, EzVital>(key, vital));
            else return false;
            return Send(player, list);
        }

        public static bool Remove(BasePlayer player, string key)
        {
            if (player == null) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Remove(player, key));
                return true;
            }
            if (!Shown.TryGetValue(player.EzId(), out List<KeyValuePair<string, EzVital>> list) || list.RemoveAll(p => p.Key == key) == 0) return false;
            return Send(player, list);
        }

        // Removes every entry for the player, from every plugin.
        public static bool Clear(BasePlayer player)
        {
            if (player == null) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Clear(player));
                return true;
            }
            Shown.Remove(player.EzId());
            return Send(player, new List<KeyValuePair<string, EzVital>>());
        }

        // Sends the player's list again, for example after a respawn if the game dropped it.
        public static bool Resend(BasePlayer player)
            => player != null && Shown.TryGetValue(player.EzId(), out List<KeyValuePair<string, EzVital>> list) && Send(player, list);

        public static bool Has(BasePlayer player, string key)
            => player != null && Shown.TryGetValue(player.EzId(), out List<KeyValuePair<string, EzVital>> list) && list.Exists(p => p.Key == key);

        internal static void Forget(ulong playerId) => Shown.Remove(playerId);

        private static bool Send(BasePlayer player, List<KeyValuePair<string, EzVital>> list)
        {
            CommunityEntity community = CommunityEntity.ServerInstance;
            if (community == null || player.net?.connection == null) return false;
            CustomVitals message = new CustomVitals { ShouldPool = false, vitals = new List<CustomVitalInfo>(list.Count) };
            foreach (KeyValuePair<string, EzVital> pair in list)
            {
                EzVital v = pair.Value;
                message.vitals.Add(new CustomVitalInfo
                {
                    ShouldPool = false,
                    backgroundColor = v.Background,
                    leftTextColor = v.LeftColor,
                    rightTextColor = v.RightColor,
                    iconColor = v.IconColor,
                    leftText = v.Left ?? string.Empty,
                    rightText = v.Right ?? string.Empty,
                    icon = v.Icon ?? string.Empty,
                    active = v.Active,
                    timeLeft = v.TimeLeft,
                });
            }
            community.SendCustomVitals(player, message);
            return true;
        }
    }

    // One choice in a pie menu.
    public class EzPieItem
    {
        public string Name;
        public string Description;
        // A sprite path such as "assets/icons/close.png", or a server image id in ImageId.
        public string Sprite;
        public uint ImageId;
        public bool Disabled;
        public bool Selected;
        public int Order;
        // Passed to the game as is.
        public int ColorMode;
        public Color Color = Color.White;
        public Action<BasePlayer> OnPick;
        // Run when the player picks it while it is disabled.
        public Action<BasePlayer> OnDisabledPick;
        // Run by the item's left and right arrows; the arrows only show when one is set.
        public Action<BasePlayer> OnNext;
        public Action<BasePlayer> OnPrevious;
    }

    // The game's own pie menu, the round menu used for doors and tools, filled with your choices.
    //
    //   EzPie.Open(player, _callbacks, new[]
    //   {
    //       new EzPieItem { Name = "Home", Sprite = "assets/icons/home.png", OnPick = p => Home(p) },
    //       new EzPieItem { Name = "Close", Sprite = "assets/icons/close.png" },
    //   });
    public static class EzPie
    {
        public static bool Open(BasePlayer player, CommandCallbackHandler callbacks, IList<EzPieItem> items, Action<BasePlayer> onClose = null)
        {
            if (player == null || callbacks == null || items == null || items.Count == 0) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Open(player, callbacks, items, onClose));
                return true;
            }
            CommunityEntity community = CommunityEntity.ServerInstance;
            if (community == null || player.net?.connection == null) return false;
            string id = player.UserIDString + ".pie.";
            // The choices only work while this menu is open: picking one or closing the menu drops them all,
            // and a new menu drops the last one's.
            string menu = id + "menu";
            CommandCallbackHandler.ForgetWindow(player.EzId(), menu);
            CommandCallbackHandler.ForgetWindow(player.EzId(), menu + ".close");
            CustomPie pie = new CustomPie { ShouldPool = false, menus = new List<CustomPieMenu>(items.Count), closeCommand = Command(player, callbacks, id + "close", menu + ".close", true, onClose) };
            for (int i = 0; i < items.Count; i++)
            {
                EzPieItem item = items[i];
                if (item == null) continue;
                pie.menus.Add(new CustomPieMenu
                {
                    ShouldPool = false,
                    name = item.Name ?? string.Empty,
                    description = item.Description ?? string.Empty,
                    sprite = item.Sprite ?? string.Empty,
                    imageId = item.ImageId,
                    disabled = item.Disabled,
                    selected = item.Selected,
                    order = item.Order,
                    colorMode = item.ColorMode,
                    color = item.Color,
                    command = Command(player, callbacks, id + i, menu, true, item.OnPick),
                    disabledCommand = Command(player, callbacks, id + i + ".disabled", menu, true, item.OnDisabledPick),
                    nextCommand = Command(player, callbacks, id + i + ".next", menu, false, item.OnNext),
                    prevCommand = Command(player, callbacks, id + i + ".prev", menu, false, item.OnPrevious),
                });
            }
            community.SendPie(player, pie);
            return true;
        }

        private static string Command(BasePlayer player, CommandCallbackHandler callbacks, string name, string menu, bool closes, Action<BasePlayer> action)
        {
            if (action == null) return string.Empty;
            callbacks.RegisterCommand(player, name, menu, arg =>
            {
                BasePlayer p = arg?.Connection?.player as BasePlayer;
                if (p == null) return;
                // A pick keeps the close command, in case the game sends it after the pick.
                if (closes) CommandCallbackHandler.ForgetWindow(p.EzId(), menu);
                if (closes && menu.EndsWith(".close", StringComparison.Ordinal)) CommandCallbackHandler.ForgetWindow(p.EzId(), menu.Substring(0, menu.Length - 6));
                action(p);
            });
            return callbacks.CommandFor(name).TrimEnd();
        }
    }
}
