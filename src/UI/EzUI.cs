// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Oxide.Core;
using Oxide.Core.Plugins;
using Oxide.Game.Rust.Libraries;
#if FERRITE
using Ferrite;
#else
using UnityEngine;
#endif

namespace EZPZ.UI
{
    // Sends containers to players.
    public static class EzUI
    {
        // Builds the window's JSON and sends it in one AddUI call through the host's CuiHelper, so
        // CanUseUI can block it like any other UI. Returns false when the player can't get it or a
        // plugin blocked it. Callbacks on the window are registered for this player only, so another
        // player can't trigger them. Calls from other threads are moved to the next server frame,
        // because the game only sends from the main thread; those return true.
        public static bool Show(BasePlayer player, BaseContainer container, bool registerCallbacks = true)
        {
            if (container == null || player == null) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Show(player, container, registerCallbacks));
                return true;
            }
            BaseContainer root = container.Root ?? container;
            ReplaceOnRedraw(root);
            return ShowOne(player, root, root.Scalable ? ToJson(root, EzScale.Of(player)) : ToJson(root), registerCallbacks);
        }

        // A RedrawOnce window carries destroyUi, so the second send replaces the first instead of
        // leaving a copy on the client that EzUI.Destroy can't reach.
        private static void ReplaceOnRedraw(BaseContainer root)
        {
            if (root.RedrawDelay > 0f) root.DestroyFirst = true;
        }

        private static bool ShowOne(BasePlayer player, BaseContainer root, string json, bool registerCallbacks)
        {
            // A HideOnDeath window shown during the death screen is kept for the respawn instead.
            if (root.KeepOnDeath && (player.IsDead() || Lifecycle.IsHidden(player)))
            {
                if (player.net?.connection == null) return false;
                Lifecycle.Keep(player, root, json);
                Shown(player, root, registerCallbacks);
                Lifecycle.Bump(player, root.Name);
                return true;
            }
            CommandCallbackHandler.PruneIfDue();
            if (!UiPath.Add(player, json)) return false;
            OpenWindows.Shown(player, root);
            AutoRedraw.Shown(player, root);
            UiDebug.Record(player, root.Name, json.Length);
            UiStats.Shown(root.Name, json.Length);
            Shown(player, root, registerCallbacks);
            if (root.KeepOnDeath) Lifecycle.Keep(player, root, json);
            if (root.RedrawDelay > 0f) Lifecycle.Shown(player, root, json);
            else Lifecycle.Bump(player, root.Name);
            // The parent's pending redraw would replace it, and this window with it, so that redraw is skipped.
            if (!string.IsNullOrEmpty(root.ParentName)) Lifecycle.Bump(player, root.ParentName);
            return true;
        }

        // Shows the same window to each player, building its JSON once. Returns how many got it.
        public static int Show(IEnumerable<BasePlayer> players, BaseContainer container)
        {
            if (players == null || container == null) return 0;
            if (!MainThread.IsCurrent)
            {
                List<BasePlayer> copy = new List<BasePlayer>(players);
                Interface.Oxide.NextTick(() => Show(copy, container));
                return 0;
            }
            string json = null;
            int shown = 0;
            BaseContainer root = container.Root ?? container;
            ReplaceOnRedraw(root);
            // A window shown at each player's own size is built once per size in use.
            Dictionary<float, string> bySize = root.Scalable ? new Dictionary<float, string>() : null;
            foreach (BasePlayer player in players)
            {
                if (player?.net?.connection == null) continue;
                string own;
                if (bySize == null) own = json ??= ToJson(root);
                else
                {
                    float scale = EzScale.Of(player);
                    if (!bySize.TryGetValue(scale, out own)) bySize[scale] = own = ToJson(root, scale);
                }
                if (!ShowOne(player, root, own, true)) continue;
                shown++;
            }
            return shown;
        }

        private static void Shown(BasePlayer player, BaseContainer root, bool registerCallbacks)
        {
            // With DestroyExisting the client drops the old copy first, so its old callbacks can't be
            // clicked any more and go too, even when the new copy has none.
            if (root.DestroyFirst) CommandCallbackHandler.ForgetWindow(player.EzId(), root.Name);
            if (registerCallbacks && root.Callbacks != null)
                CommandCallbackHandler.Register(player.EzId(), root.Name, root.Callbacks);
        }

        // Sends JSON that is already built, such as a window memoized with ToJson or a patch from
        // EzPatch.ToJson, through the same path as Show. Callbacks are not registered for it.
        public static bool Send(BasePlayer player, string json)
        {
            if (player == null || string.IsNullOrEmpty(json)) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Send(player, json));
                return true;
            }
            if (!UiPath.Add(player, json)) return false;
            AutoRedraw.Sent(player, json);
            return true;
        }

        // Sends the same JSON to each player. Returns how many got it.
        public static int Send(IEnumerable<BasePlayer> players, string json)
        {
            if (players == null || string.IsNullOrEmpty(json)) return 0;
            if (!MainThread.IsCurrent)
            {
                List<BasePlayer> copy = new List<BasePlayer>(players);
                Interface.Oxide.NextTick(() => Send(copy, json));
                return 0;
            }
            int sent = 0;
            foreach (BasePlayer player in players)
            {
                if (!UiPath.Add(player, json)) continue;
                AutoRedraw.Sent(player, json);
                sent++;
            }
            return sent;
        }

        // Changes elements that are already on screen in place, without rebuilding them: all the
        // patches go to the player in one message. See EzPatch.
        public static bool Update(BasePlayer player, params EzPatch[] patches)
        {
            if (player == null || patches == null || patches.Length == 0) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Update(player, patches));
                return true;
            }
            string json = EzPatch.ToJson(EzPatch.AnyScalable(patches) ? EzScale.Of(player) : 1f, patches);
            bool sent = UiPath.Add(player, json);
            if (!sent) return false;
            AutoRedraw.Patched(player, patches);
            UiStats.Updated(patches[0]?.Name, json.Length, 1);
            return true;
        }

        public static int Update(IEnumerable<BasePlayer> players, params EzPatch[] patches)
        {
            if (players == null || patches == null || patches.Length == 0) return 0;
            if (!MainThread.IsCurrent)
            {
                List<BasePlayer> copy = new List<BasePlayer>(players);
                Interface.Oxide.NextTick(() => Update(copy, patches));
                return 0;
            }
            if (EzPatch.AnyScalable(patches))
            {
                // Built once per UI size in use, like Show.
                int count = 0;
                Dictionary<float, string> bySize = new Dictionary<float, string>();
                foreach (BasePlayer player in players)
                {
                    if (player?.net?.connection == null) continue;
                    float scale = EzScale.Of(player);
                    if (!bySize.TryGetValue(scale, out string own)) bySize[scale] = own = EzPatch.ToJson(scale, patches);
                    if (!UiPath.Add(player, own)) continue;
                    AutoRedraw.Patched(player, patches);
                    count++;
                    UiStats.Updated(patches[0]?.Name, own.Length, 1);
                }
                return count;
            }
            string json = EzPatch.ToJson(patches);
            int sent = 0;
            foreach (BasePlayer player in players)
            {
                if (!UiPath.Add(player, json)) continue;
                AutoRedraw.Patched(player, patches);
                sent++;
            }
            if (sent > 0) UiStats.Updated(patches[0]?.Name, json.Length, sent);
            return sent;
        }

        // Closes a window through the host's CuiHelper, so OnDestroyUI fires. When the name is a
        // window that was shown with callbacks, those callbacks are forgotten too, so closed windows
        // don't pile up callbacks over a long wipe. Returns false when the player can't be sent to.
        public static bool Destroy(BasePlayer player, string name)
        {
            if (player == null || string.IsNullOrEmpty(name)) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Destroy(player, name));
                return true;
            }
            CommandCallbackHandler.ForgetWindow(player.EzId(), name);
            Lifecycle.Forget(player, name);
            EzAnimate.Stop(player, name);
            EzCountdown.Stop(player, name);
            OpenWindows.Closed(player, name);
            EzInputs.WindowClosed(player, name);
            UiStats.Destroyed(name);
            return UiPath.Destroy(player, name);
        }

        public static bool Destroy(BasePlayer player, BaseContainer container)
        {
            return container != null && Destroy(player, container.Name);
        }

        // Destroys every element of the window by name, children first, in one go, so each part plays
        // its own fade out (see EzFade). Keep the container the window was shown with, or build it again
        // with the same names: generated child names are only known to that object.
        public static bool DestroyAll(BasePlayer player, BaseContainer container)
        {
            if (player == null || container == null) return false;
            BaseContainer root = container.Root ?? container;
            List<BaseContainer> elements = root.Elements;
            if (elements == null) return Destroy(player, root.Name);
            string[] names = new string[elements.Count];
            for (int i = 0; i < names.Length; i++) names[i] = elements[names.Length - 1 - i].Name;
            return DestroyAll(player, names);
        }

        // Destroys the named elements in the order given; list children before their parents.
        public static bool DestroyAll(BasePlayer player, params string[] names)
        {
            if (player == null || names == null || names.Length == 0) return false;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => DestroyAll(player, names));
                return true;
            }
            bool any = false;
            foreach (string name in names)
            {
                if (string.IsNullOrEmpty(name)) continue;
                CommandCallbackHandler.ForgetWindow(player.EzId(), name);
                Lifecycle.Forget(player, name);
                EzAnimate.Stop(player, name);
                EzCountdown.Stop(player, name);
                OpenWindows.Closed(player, name);
                EzInputs.WindowClosed(player, name);
                any |= UiPath.Destroy(player, name);
            }
            return any;
        }

        // Safe to call from any thread.
        public static string ToJson(BaseContainer container) => ToJson(container, 1f);

        // The same at a UI size (see EzScale): offsets and font sizes are multiplied by scale.
        public static string ToJson(BaseContainer container, float scale)
        {
            if (container == null) return "[]";
            BaseContainer root = container.Root ?? container;
            Json json = Json.Rent();
            json.Scale = scale > 0f ? scale : 1f;
            json.BeginArray();
            List<BaseContainer> elements = root.Elements;
            if (elements != null)
                for (int i = 0; i < elements.Count; i++) elements[i].Write(json);
            else
                root.Write(json);
            json.EndArray();
            if (elements != null) ClickCheck.Check(root);
            LayoutCheck.Check(root);
            return json.ToStringAndReturn();
        }
    }

    // Every add and destroy goes through the host's CuiHelper, the same path plugins' own CUI takes,
    // so CanUseUI and OnDestroyUI fire and a host that tracks UI sees all of it. A host whose CuiHelper
    // has a different shape (Carbon converts the extension) gets the same steps done here.
    internal static class UiPath
    {
        private static bool _ownPath;

        internal static bool Add(BasePlayer player, string json)
        {
            // A sleeper whose client has left still has net, but nothing to send to.
            if (player?.net?.connection == null) return false;
            if (!_ownPath)
            {
                try { return AddThroughHost(player, json); }
                catch (MissingMethodException) { _ownPath = true; }
                catch (TypeLoadException) { _ownPath = true; }
            }
            if (Interface.CallHook("CanUseUI", player, json) != null) return false;
            Rpc(player, "AddUI", json);
            return true;
        }

        internal static bool Destroy(BasePlayer player, string name)
        {
            if (player?.net == null) return false;
            if (!_ownPath)
            {
                try { return DestroyThroughHost(player, name); }
                catch (MissingMethodException) { _ownPath = true; }
                catch (TypeLoadException) { _ownPath = true; }
            }
            Interface.CallHook("OnDestroyUI", player, name);
            Rpc(player, "DestroyUI", name);
            return true;
        }

        // Each host call sits in its own method, so a missing method fails the call to it, where it is caught.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool AddThroughHost(BasePlayer player, string json) => Oxide.Game.Rust.Cui.CuiHelper.AddUi(player, json);

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool DestroyThroughHost(BasePlayer player, string name) => Oxide.Game.Rust.Cui.CuiHelper.DestroyUi(player, name);

        private static void Rpc(BasePlayer player, string function, string payload)
        {
            Network.Connection connection = player.net?.connection;
            if (connection != null) CommunityEntity.ServerInstance?.ClientRPC(RpcTarget.Player(function, connection), payload);
        }
    }

    // Knows which thread is the server's main thread. The extension records it when Oxide loads it.
    internal static class MainThread
    {
        private static int _id = -1;

        internal static void Capture() => _id = System.Threading.Thread.CurrentThread.ManagedThreadId;

        internal static void CaptureIfUnknown()
        {
            if (_id < 0) Capture();
        }

        internal static bool IsCurrent => _id < 0 || System.Threading.Thread.CurrentThread.ManagedThreadId == _id;
    }

    // Routes button and input field clicks back into plugin code. Each plugin gets one console
    // command, "<plugin>.callback", and the first argument names the callback to run. Callbacks are
    // kept per player, so a player can only run callbacks from windows they were actually shown.
    //
    // Nothing is kept longer than it is useful: a window shown again with DestroyExisting replaces
    // that window's old callbacks, and EzUI.Destroy and DestroyAll forget the callbacks of the names
    // they are given. A window closed any other way (a CloseOnPress or WithClose button, a plain
    // CuiHelper.DestroyUi, destroying its parent) keeps its callbacks until the player leaves, except
    // that callbacks with generated names only last two shows of their window. Players who have left
    // are dropped every minute.
    public class CommandCallbackHandler
    {
        // The longest callback name a client may send. Longer ones can't have been registered.
        private const int MaxNameLength = 128;
        private const int PruneIntervalMs = 60000;
        // Callbacks with generated names one player may hold per plugin before the oldest are dropped.
        // Only reached by windows without a fixed name, which get a new name on every build.
        private const int MaxGenerated = 4096;

        private sealed class Entry
        {
            public Action<ConsoleSystem.Arg> Action;
            public string Window;
            public bool Generated;
        }

        private sealed class PlayerCallbacks
        {
            public readonly Dictionary<string, Entry> ByName = new Dictionary<string, Entry>(StringComparer.Ordinal);
            public readonly Dictionary<string, List<string>> ByWindow = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            // Generated names from the last two shows of each window. A button without a name gets a
            // new one on every build, so a window shown again without DestroyExisting, or closed on the
            // client, would otherwise leave the old ones behind until the player leaves.
            public readonly Dictionary<string, HashSet<string>> LastGenerated = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            public readonly Dictionary<string, HashSet<string>> PrevGenerated = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            // Generated names in the order they were added, for the MaxGenerated cap.
            public Queue<string> GeneratedOrder;
        }

        // The shape of BaseContainer.NewName: 16 lowercase hex digits. Fixed names a plugin gives, such
        // as "{userid}.buy", don't look like this.
        private static bool IsGenerated(string name)
        {
            if (name == null || name.Length != 16) return false;
            for (int i = 0; i < 16; i++)
            {
                char c = name[i];
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            }
            return true;
        }

        // Everything one plugin holds. A plugin may create more than one handler; they all share it.
        private sealed class Store
        {
            public readonly Dictionary<ulong, PlayerCallbacks> Players = new Dictionary<ulong, PlayerCallbacks>();
        }

        private static readonly Dictionary<Plugin, CommandCallbackHandler> ByPlugin = new Dictionary<Plugin, CommandCallbackHandler>();
        private static int _lastPrune = Environment.TickCount;

        // "plugin: window (n callbacks)" for each window that holds callbacks for the player, for ezpz.ui.
        internal static List<string> Describe(ulong playerId)
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<Plugin, CommandCallbackHandler> pair in ByPlugin)
            {
                if (!pair.Value._store.Players.TryGetValue(playerId, out PlayerCallbacks callbacks)) continue;
                foreach (KeyValuePair<string, List<string>> window in callbacks.ByWindow)
                    lines.Add($"{pair.Key.Name}: {window.Key} ({window.Value.Count} callbacks)");
                int loose = callbacks.ByName.Count;
                foreach (List<string> names in callbacks.ByWindow.Values) loose -= names.Count;
                if (loose > 0) lines.Add($"{pair.Key.Name}: {loose} callbacks not tied to a window");
            }
            return lines;
        }

        private readonly Store _store;
        private readonly Plugin _plugin;
        private readonly string _prefix;

        public CommandCallbackHandler(Plugin plugin)
        {
            _plugin = plugin ?? throw new ArgumentNullException(nameof(plugin), "CommandCallbackHandler needs the plugin that owns it; pass this.");
            // Plugins make their handler on the main thread; a host that never loaded the extension
            // itself (so never recorded the thread) gets it from here instead.
            MainThread.CaptureIfUnknown();
            string command = plugin.Name.ToLowerInvariant() + ".callback";
            _prefix = command + " ";
            if (ByPlugin.TryGetValue(plugin, out CommandCallbackHandler first))
            {
                _store = first._store;
                return;
            }
            // A reloaded plugin is a new object; drop what the old copy left behind.
            List<Plugin> stale = null;
            foreach (Plugin old in ByPlugin.Keys)
                if (old.Name == plugin.Name) (stale ??= new List<Plugin>()).Add(old);
            if (stale != null)
                foreach (Plugin old in stale) ByPlugin.Remove(old);
            DragEvents.RemoveOwner(plugin.Name);
            _store = new Store();
            ByPlugin[plugin] = this;
            AddConsoleCommand(command, plugin, OnCommand);
            try
            {
                ForgetOnUnload(plugin);
            }
            catch (MissingFieldException)
            {
                // Carbon has no OnRemovedFromManager; the next load of the plugin clears it instead.
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void ForgetOnUnload(Plugin plugin)
        {
            plugin.OnRemovedFromManager?.Add((p, manager) =>
            {
                _store.Players.Clear();
                ByPlugin.Remove(p);
                DragEvents.RemoveOwner(p.Name);
            });
        }

        // Runs when the player moves a draggable whose name starts with prefix. The draggable needs a
        // PositionRPC so the client reports moves; position is in the form that PositionRPC names.
        public void OnDrag(string prefix, Action<BasePlayer, string, Vector3, DragPosition> moved)
        {
            if (prefix == null || moved == null) return;
            DragEvents.Add(new DragEvents.Listener { Prefix = prefix, OnMove = moved, Owner = _plugin.Name });
        }

        // Runs when the player drops a draggable whose name (or the one it swapped with) starts with prefix.
        public void OnDrop(string prefix, Action<BasePlayer, EzDrop> dropped)
        {
            if (prefix == null || dropped == null) return;
            DragEvents.Add(new DragEvents.Listener { Prefix = prefix, OnDrop = dropped, Owner = _plugin.Name });
        }

        // Oxide's three argument AddConsoleCommand. Hosts that only offer a longer overload with
        // optional parameters (Carbon) get that one, called with its defaults.
        internal static void AddConsoleCommand(string command, Plugin plugin, Func<ConsoleSystem.Arg, bool> callback)
        {
            Command library = Interface.Oxide.GetLibrary<Command>();
            if (library == null) return;
            try
            {
                AddConsoleCommandDirect(library, command, plugin, callback);
                return;
            }
            catch (MissingMethodException) { }

            foreach (System.Reflection.MethodInfo method in library.GetType().GetMethods())
            {
                if (method.Name != "AddConsoleCommand") continue;
                System.Reflection.ParameterInfo[] parameters = method.GetParameters();
                if (parameters.Length < 3 || parameters[0].ParameterType != typeof(string) || !parameters[1].ParameterType.IsInstanceOfType(plugin)
                    || parameters[2].ParameterType != typeof(Func<ConsoleSystem.Arg, bool>)) continue;
                object[] args = new object[parameters.Length];
                args[0] = command;
                args[1] = plugin;
                args[2] = callback;
                for (int i = 3; i < parameters.Length; i++)
                {
                    Type type = parameters[i].ParameterType;
                    args[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : type.IsValueType ? Activator.CreateInstance(type) : null;
                }
                method.Invoke(library, args);
                return;
            }
            Interface.Oxide.LogError("[{0}] Couldn't register the console command {1}; this Oxide host has no AddConsoleCommand that takes a callback, so its UI buttons won't respond.", plugin.Name, command);
        }

        // Kept separate so a host without this overload fails here, where it can be caught.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void AddConsoleCommandDirect(Command library, string command, Plugin plugin, Func<ConsoleSystem.Arg, bool> callback)
            => library.AddConsoleCommand(command, plugin, callback);

        internal string CommandFor(string name) => _prefix + name + " ";

        // Callback names travel as one console argument, so anything but letters, digits, '.', '_'
        // and '-' is dropped. Spaces or brackets in a name (from a file or player name) would
        // otherwise split or garble the command. A name with nothing usable left gets a random one.
        internal static string Clean(string name)
        {
            for (int i = 0; i < name.Length; i++)
                if (!IsSafe(name[i])) return Strip(name);
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) : name;
        }

        private static bool IsSafe(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '.' || c == '_' || c == '-';

        private static string Strip(string name)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(Math.Min(name.Length, MaxNameLength));
            foreach (char c in name)
                if (IsSafe(c) && sb.Length < MaxNameLength) sb.Append(c);
            return sb.Length > 0 ? sb.ToString() : BaseContainer.NewName();
        }

        public void RegisterCommand(BasePlayer player, string name, Action<ConsoleSystem.Arg> callback)
        {
            if (player == null || string.IsNullOrEmpty(name)) return;
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => RegisterCommand(player, name, callback));
                return;
            }
            Set(_store, player.EzId(), Clean(name), callback, null);
        }

        // The same, listed under a window name so ForgetWindow drops it. Main thread only.
        internal void RegisterCommand(BasePlayer player, string name, string window, Action<ConsoleSystem.Arg> callback)
            => Set(_store, player.EzId(), Clean(name), callback, window);

        public void RegisterSecureCommand(BasePlayer player, string name, Action<ConsoleSystem.Arg> callback) => RegisterCommand(player, name, callback);

        // Forgets every callback this plugin holds for a player, for example when they disconnect.
        public void Clear(ulong playerId)
        {
            if (!MainThread.IsCurrent)
            {
                Interface.Oxide.NextTick(() => Clear(playerId));
                return;
            }
            _store.Players.Remove(playerId);
        }

        // How many callbacks this plugin holds, over all players.
        public int Count
        {
            get
            {
                int count = 0;
                foreach (PlayerCallbacks callbacks in _store.Players.Values) count += callbacks.ByName.Count;
                return count;
            }
        }

        internal static void Register(ulong playerId, string window, List<PendingCallback> callbacks)
        {
            PruneIfDue();
            for (int i = 0; i < callbacks.Count; i++)
            {
                CommandCallbackHandler handler = callbacks[i].Handler;
                if (handler != null) Set(handler._store, playerId, callbacks[i].Name, callbacks[i].Action, window);
            }
            if (window == null) return;
            // Each plugin's store moves on one show, even when the window has several of its buttons.
            Store first = null;
            List<Store> more = null;
            for (int i = 0; i < callbacks.Count; i++)
            {
                Store store = callbacks[i].Handler?._store;
                if (store == null || store == first || (more != null && more.Contains(store))) continue;
                if (first == null) first = store;
                else (more ??= new List<Store>()).Add(store);
                Rotate(store, playerId, window, callbacks);
            }
        }

        // Drops the generated callbacks from the show before the last one of this window, unless this
        // show or the last one still has them. A window replaced with DestroyExisting was already
        // forgotten, so nothing is dropped twice.
        private static void Rotate(Store store, ulong playerId, string window, List<PendingCallback> callbacks)
        {
            if (!store.Players.TryGetValue(playerId, out PlayerCallbacks own)) return;
            HashSet<string> now = null;
            for (int i = 0; i < callbacks.Count; i++)
                if (callbacks[i].Handler?._store == store && IsGenerated(callbacks[i].Name))
                    (now ??= new HashSet<string>(StringComparer.Ordinal)).Add(callbacks[i].Name);
            own.LastGenerated.TryGetValue(window, out HashSet<string> last);
            if (own.PrevGenerated.TryGetValue(window, out HashSet<string> prev))
            {
                HashSet<string> dropped = null;
                foreach (string name in prev)
                {
                    if ((now != null && now.Contains(name)) || (last != null && last.Contains(name))) continue;
                    if (!own.ByName.TryGetValue(name, out Entry entry) || entry.Window != window || !entry.Generated) continue;
                    own.ByName.Remove(name);
                    (dropped ??= new HashSet<string>(StringComparer.Ordinal)).Add(name);
                }
                if (dropped != null && own.ByWindow.TryGetValue(window, out List<string> names))
                {
                    names.RemoveAll(dropped.Contains);
                    if (names.Count == 0) own.ByWindow.Remove(window);
                }
            }
            if (last != null) own.PrevGenerated[window] = last;
            else own.PrevGenerated.Remove(window);
            if (now != null) own.LastGenerated[window] = now;
            else own.LastGenerated.Remove(window);
        }

        internal static void ForgetWindow(ulong playerId, string window)
        {
            if (ByPlugin.Count == 0) return;
            foreach (CommandCallbackHandler handler in ByPlugin.Values)
                if (handler._store.Players.TryGetValue(playerId, out PlayerCallbacks callbacks)) Forget(callbacks, window);
        }

        private static void Forget(PlayerCallbacks callbacks, string window)
        {
            if (window == null) return;
            if (callbacks.LastGenerated.Count > 0) callbacks.LastGenerated.Remove(window);
            if (callbacks.PrevGenerated.Count > 0) callbacks.PrevGenerated.Remove(window);
            if (!callbacks.ByWindow.TryGetValue(window, out List<string> names)) return;
            for (int i = 0; i < names.Count; i++)
                if (callbacks.ByName.TryGetValue(names[i], out Entry entry) && entry.Window == window) callbacks.ByName.Remove(names[i]);
            callbacks.ByWindow.Remove(window);
        }

        private static void Set(Store store, ulong playerId, string name, Action<ConsoleSystem.Arg> action, string window)
        {
            if (!store.Players.TryGetValue(playerId, out PlayerCallbacks callbacks))
                store.Players[playerId] = callbacks = new PlayerCallbacks();
            if (callbacks.ByName.TryGetValue(name, out Entry entry))
            {
                entry.Action = action;
                // Shown again, so it counts as new for the cap below.
                if (entry.Generated) Track(callbacks, name);
                // Already listed under this window, so the list doesn't grow on every refresh.
                if (entry.Window == window) return;
                // Moved to another window: off the old window's list, so moving back doesn't list it twice.
                if (entry.Window != null) Unlist(callbacks, entry.Window, name);
                entry.Window = window;
            }
            else
            {
                bool generated = IsGenerated(name);
                callbacks.ByName[name] = new Entry { Action = action, Window = window, Generated = generated };
                if (generated) Track(callbacks, name);
            }
            if (window == null) return;
            if (!callbacks.ByWindow.TryGetValue(window, out List<string> names))
                callbacks.ByWindow[window] = names = new List<string>();
            names.Add(name);
        }

        private static void Unlist(PlayerCallbacks callbacks, string window, string name)
        {
            if (!callbacks.ByWindow.TryGetValue(window, out List<string> names)) return;
            names.Remove(name);
            if (names.Count > 0) return;
            callbacks.ByWindow.Remove(window);
            callbacks.LastGenerated.Remove(window);
            callbacks.PrevGenerated.Remove(window);
        }

        // Keeps generated callbacks under MaxGenerated per player. A window without a fixed name gets a
        // new name on every build, so its old shows can't be told apart by window; the oldest go first.
        // Fixed names are never dropped here.
        private static void Track(PlayerCallbacks callbacks, string name)
        {
            Queue<string> order = callbacks.GeneratedOrder ??= new Queue<string>();
            order.Enqueue(name);
            if (order.Count <= MaxGenerated) return;
            // Names already dropped some other way are still queued; leave those out first, keep each name
            // at its latest show, then drop the least recently shown down to three quarters, so this runs
            // once per thousand or so new names.
            string[] queued = order.ToArray();
            List<string> latest = new List<string>(queued.Length);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = queued.Length - 1; i >= 0; i--)
                if (callbacks.ByName.TryGetValue(queued[i], out Entry e) && e.Generated && seen.Add(queued[i])) latest.Add(queued[i]);
            latest.Reverse();
            Queue<string> live = new Queue<string>(latest);
            int keep = MaxGenerated * 3 / 4;
            while (live.Count > keep)
            {
                string oldest = live.Dequeue();
                if (!callbacks.ByName.TryGetValue(oldest, out Entry entry)) continue;
                callbacks.ByName.Remove(oldest);
                if (entry.Window != null) Unlist(callbacks, entry.Window, oldest);
            }
            callbacks.GeneratedOrder = live;
        }

        // Drops the callbacks of players who are no longer connected, at most once a minute.
        internal static void PruneIfDue()
        {
            int now = Environment.TickCount;
            if (unchecked(now - _lastPrune) < PruneIntervalMs) return;
            _lastPrune = now;
            Prune();
        }

        internal static void Prune()
        {
            HashSet<ulong> connected = new HashSet<ulong>();
            foreach (BasePlayer player in BasePlayer.activePlayerList)
                if (player != null && player.net?.connection != null) connected.Add(player.EzId());
            PlayerKeys.PruneAll(connected);
            List<ulong> gone = null;
            foreach (CommandCallbackHandler handler in ByPlugin.Values)
            {
                Dictionary<ulong, PlayerCallbacks> players = handler._store.Players;
                if (players.Count == 0) continue;
                foreach (ulong id in players.Keys)
                    if (!connected.Contains(id)) (gone ??= new List<ulong>()).Add(id);
                if (gone == null) continue;
                foreach (ulong id in gone) players.Remove(id);
                gone.Clear();
            }
        }

        private bool OnCommand(ConsoleSystem.Arg arg)
        {
            BasePlayer player = arg?.Connection?.player as BasePlayer;
            if (player == null) return true;
            string name = arg.GetString(0);
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength) return true;
            if (!_store.Players.TryGetValue(player.EzId(), out PlayerCallbacks callbacks)) return true;
            if (!callbacks.ByName.TryGetValue(name, out Entry entry) || entry.Action == null) return true;
            try
            {
                entry.Action(arg);
            }
            catch (Exception ex)
            {
                Interface.Oxide.LogException($"[{_plugin.Name}] UI callback '{name}' failed", ex);
            }
            return true;
        }
    }
}
