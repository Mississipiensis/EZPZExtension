// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Text;
using Oxide.Core;
using Oxide.Core.Plugins;
#if FERRITE
using Ferrite;
#else
using UnityEngine;
#endif

namespace EZPZ.UI
{
    // Remembers the last windows each player was sent, for the ezpz.ui console command.
    internal static class UiDebug
    {
        private const int Keep = 20;

        private struct Sent
        {
            public string Name;
            public int Bytes;
            public DateTime At;
        }

        private static readonly Dictionary<ulong, Queue<Sent>> Recent = new Dictionary<ulong, Queue<Sent>>();

        internal static void Prune(HashSet<ulong> connected) => PlayerKeys.Prune(Recent, connected);

        internal static void Record(BasePlayer player, string name, int bytes)
        {
            if (!Recent.TryGetValue(player.EzId(), out Queue<Sent> queue))
            {
                if (Recent.Count > 1000) Recent.Clear();
                Recent[player.EzId()] = queue = new Queue<Sent>(Keep);
            }
            if (queue.Count == Keep) queue.Dequeue();
            queue.Enqueue(new Sent { Name = name, Bytes = bytes, At = DateTime.UtcNow });
        }

        internal static void Forget(ulong playerId) => Recent.Remove(playerId);

        internal static string Report(BasePlayer player)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"EZPZ UI for {player.displayName} ({player.UserIDString}){(player.IsDead() ? ", dead" : string.Empty)}{(Lifecycle.IsHidden(player) ? ", HUD hidden until respawn" : string.Empty)}");
            sb.AppendLine("Last windows sent (newest last):");
            if (Recent.TryGetValue(player.EzId(), out Queue<Sent> queue) && queue.Count > 0)
                foreach (Sent s in queue) sb.AppendLine(FormattableString.Invariant($"  {s.At:HH:mm:ss}  {s.Name}  {s.Bytes:N0} bytes"));
            else
                sb.AppendLine("  none since the server started");
            List<string> callbacks = CommandCallbackHandler.Describe(player.EzId());
            sb.AppendLine("Windows with click callbacks:");
            if (callbacks.Count == 0) sb.AppendLine("  none");
            foreach (string line in callbacks) sb.AppendLine("  " + line);
            sb.AppendLine("Animations running: " + EzAnimate.Count(player));
            return sb.ToString().TrimEnd();
        }
    }

    // The extension's own plugin, so it can have a console command: ezpz.ui <player name or id>.
    internal sealed class EzpzCore : CSPlugin
    {
        public EzpzCore()
        {
            Name = "EzpzCore";
            Title = "EZPZ";
            Author = "Mississipiensis";
            Version = new VersionNumber(1, 0, 0);
        }

        [HookMethod("Init")]
        private void Init() => CommandCallbackHandler.AddConsoleCommand("ezpz.ui", this, OnCommand);

        [HookMethod("OnPlayerDisconnected")]
        private void OnPlayerDisconnected(BasePlayer player, string reason)
        {
            if (player == null) return;
            UiDebug.Forget(player.EzId());
            EzVitals.Forget(player.EzId());
        }

        // The game's reports of CUI drag and drop, passed to the plugins that asked (see CommandCallbackHandler.OnDrag).
        [HookMethod("OnCuiDraggableDrag")]
        private void OnCuiDraggableDrag(BasePlayer player, string name, Vector3 position, CommunityEntity.DraggablePositionSendType type)
            => DragEvents.Moved(player, name, position, (int)type);

        [HookMethod("OnCuiDraggableDrop")]
        private void OnCuiDraggableDrop(BasePlayer player, string dragged, string draggedSlot, string swapped, string swappedSlot)
            => DragEvents.Dropped(player, new EzDrop(dragged, draggedSlot, swapped, swappedSlot));

        private bool OnCommand(ConsoleSystem.Arg arg)
        {
            // Server console and RCON, or admins in game.
            if (arg.Connection != null && arg.Connection.authLevel < 2) return true;
            string who = arg.GetString(0);
            if (string.IsNullOrEmpty(who))
            {
                arg.ReplyWith("Usage: ezpz.ui <player name or Steam ID>, ezpz.ui usage, ezpz.ui layout");
                return true;
            }
            if (who == "usage")
            {
                string option = arg.GetString(1);
                if (option == "reset") UiStats.Reset();
                arg.ReplyWith(UiStats.Report(option == "reset" ? null : option));
                return true;
            }
            if (who == "layout")
            {
                arg.ReplyWith(LayoutCheck.Report());
                return true;
            }
            BasePlayer player = Find(who);
            arg.ReplyWith(player == null ? $"No connected player matches \"{who}\"." : UiDebug.Report(player));
            return true;
        }

        private static BasePlayer Find(string who)
        {
            BasePlayer partial = null;
            foreach (BasePlayer p in BasePlayer.activePlayerList)
            {
                if (p == null) continue;
                if (p.UserIDString == who || string.Equals(p.displayName, who, StringComparison.OrdinalIgnoreCase)) return p;
                if (partial == null && p.displayName != null && p.displayName.IndexOf(who, StringComparison.OrdinalIgnoreCase) >= 0) partial = p;
            }
            return partial;
        }
    }

    internal sealed class EzpzPluginLoader : PluginLoader
    {
        public override Type[] CorePlugins => new[] { typeof(EzpzCore) };
    }
}
