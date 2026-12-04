// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Oxide.Core;
using Oxide.Core.Plugins;

namespace EZPZ.Integrations
{
    // Typed wrappers around the hook APIs of popular plugins. Each one finds its plugin by name
    // when called, so it keeps working when that plugin is loaded, unloaded or reloaded later,
    // and every method returns a safe default when the plugin isn't there.
    public abstract class BasePluginHelper
    {
        private readonly string _name;
        private Plugin _plugin;

        protected BasePluginHelper(string name) { _name = name; }

        public Plugin Plugin
        {
            get
            {
                if (_plugin == null || !_plugin.IsLoaded)
                    _plugin = Interface.Oxide.RootPluginManager?.GetPlugin(_name);
                return _plugin != null && _plugin.IsLoaded ? _plugin : null;
            }
        }

        public bool IsLoaded => Plugin != null;

        protected object Call(string hook, params object[] args) => Plugin?.Call(hook, args);

        protected T Call<T>(string hook, params object[] args)
        {
            object result = Call(hook, args);
            return result is T value ? value : default;
        }
    }

    public sealed class KitsHelper : BasePluginHelper
    {
        public KitsHelper() : base("Kits") { }

        public bool IsKit(string name) => Call<bool>("isKit", name);
        public bool GiveKit(BasePlayer player, string name)
        {
            object result = Call("GiveKit", player, name);
            return result is bool b ? b : result == null && IsLoaded;
        }
        public string[] GetAllKits() => Call<string[]>("GetAllKits") ?? Array.Empty<string>();
        public double GetKitCooldown(ulong playerId, string name) => Call("GetPlayerKitCooldown", playerId, name) is double d ? d : 0d;
        public int GetKitUses(ulong playerId, string name) => Call<int>("GetPlayerKitUses", playerId, name);
        public string GetKitImage(string name) => Call<string>("GetKitImage", name);
        public string GetKitDescription(string name) => Call<string>("GetKitDescription", name);
    }

    public sealed class ImageLibraryHelper : BasePluginHelper
    {
        public ImageLibraryHelper() : base("ImageLibrary") { }

        public bool AddImage(string url, string name, ulong skinId = 0UL, Action callback = null) => Call<bool>("AddImage", url, name, skinId, callback);
        public string GetImage(string name, ulong skinId = 0UL) => Call<string>("GetImage", name, skinId, false);
        public bool HasImage(string name, ulong skinId = 0UL) => Call<bool>("HasImage", name, skinId);
        public bool IsReady => Call<bool>("IsReady");
    }

    public sealed class ZoneManagerHelper : BasePluginHelper
    {
        public ZoneManagerHelper() : base("ZoneManager") { }

        public bool PlayerHasFlag(BasePlayer player, string flag) => Call<bool>("PlayerHasFlag", player, flag);
        public bool HasFlag(string zoneId, string flag) => Call<bool>("HasFlag", zoneId, flag);
        public bool IsPlayerInZone(string zoneId, BasePlayer player) => Call<bool>("IsPlayerInZone", zoneId, player);
        public string[] GetPlayerZoneIDs(BasePlayer player) => Call<string[]>("GetPlayerZoneIDs", player) ?? Array.Empty<string>();
        public bool CheckZoneID(string zoneId) => Call<bool>("CheckZoneID", zoneId);
    }

    public sealed class ServerRewardsHelper : BasePluginHelper
    {
        public ServerRewardsHelper() : base("ServerRewards") { }

        public int CheckPoints(object playerId) => Call("CheckPoints", playerId) is int i ? i : 0;
        public object TakePoints(object playerId, int amount) => Call("TakePoints", playerId, amount);
        public object AddPoints(object playerId, int amount) => Call("AddPoints", playerId, amount);
    }

    public sealed class EconomicsHelper : BasePluginHelper
    {
        public EconomicsHelper() : base("Economics") { }

        public double Balance(ulong playerId) => Call("Balance", playerId) is double d ? d : 0d;
        public bool Withdraw(ulong playerId, double amount) => Call<bool>("Withdraw", playerId, amount);
        public bool Deposit(ulong playerId, double amount) => Call<bool>("Deposit", playerId, amount);
    }

    public sealed class PlaytimeTrackerHelper : BasePluginHelper
    {
        public PlaytimeTrackerHelper() : base("PlaytimeTracker") { }

        public double GetPlayTime(string playerId) => Call("GetPlayTime", playerId) is double d ? d : 0d;
    }

    public sealed class ClansHelper : BasePluginHelper
    {
        public ClansHelper() : base("Clans") { }

        public string GetClanOf(ulong playerId) => Call<string>("GetClanOf", playerId);
        public List<string> GetClanMembers(ulong playerId) => Call<List<string>>("GetClanMembers", playerId) ?? new List<string>();
        public bool IsClanMember(ulong playerId, ulong otherId) => Call<bool>("IsClanMember", playerId.ToString(), otherId.ToString());
        public bool IsMemberOrAlly(ulong playerId, ulong otherId) => Call<bool>("IsMemberOrAlly", playerId.ToString(), otherId.ToString());
        public bool IsAllyPlayer(ulong playerId, ulong otherId) => Call<bool>("IsAllyPlayer", playerId.ToString(), otherId.ToString());
    }

    public sealed class FriendsHelper : BasePluginHelper
    {
        public FriendsHelper() : base("Friends") { }

        public bool AreFriends(ulong playerId, ulong otherId) => Call("AreFriends", playerId, otherId) is bool b && b;
        public bool HasFriend(ulong playerId, ulong otherId) => Call("HasFriend", playerId, otherId) is bool b && b;
        public bool IsFriend(ulong playerId, ulong otherId) => Call("IsFriend", playerId, otherId) is bool b && b;
        public ulong[] GetFriends(ulong playerId) => Call<ulong[]>("GetFriends", playerId) ?? Array.Empty<ulong>();
    }

    public sealed class NoEscapeHelper : BasePluginHelper
    {
        public NoEscapeHelper() : base("NoEscape") { }

        public bool IsRaidBlocked(BasePlayer player) => Call("IsRaidBlocked", player) is bool b && b;
        public bool IsCombatBlocked(BasePlayer player) => Call("IsCombatBlocked", player) is bool b && b;
        public bool IsEscapeBlocked(BasePlayer player) => Call("IsEscapeBlocked", player) is bool b && b;
    }

    public sealed class SpawnsHelper : BasePluginHelper
    {
        public SpawnsHelper() : base("Spawns") { }

        public object GetSpawnsCount(string file) => Call("GetSpawnsCount", file);
        public object GetRandomSpawn(string file) => Call("GetRandomSpawn", file);
    }

    public sealed class PlayerDlcApiHelper : BasePluginHelper
    {
        public PlayerDlcApiHelper() : base("PlayerDLCAPI") { }

        public bool IsOwnedOrFreeSkin(BasePlayer player, ulong skinId) => Call("IsOwnedOrFreeSkin", player, skinId) is bool b ? b : true;
        public bool IsOwnedOrFreeItem(BasePlayer player, int itemId, ulong skinId = 0UL) => Call("IsOwnedOrFreeItem", player, itemId, skinId) is bool b ? b : true;
        public bool FilterOwnedOrFreeSkins(BasePlayer player, List<ulong> skinIds) => Call("FilterOwnedOrFreeSkins", player, skinIds) is bool b && b;
    }
}
