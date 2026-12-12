// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Oxide.Core;
#if FERRITE
using Ferrite;
#else
using UnityEngine;
#endif

namespace EZPZ.UI
{
    // How the client reports where a draggable was moved to (the game's DraggablePositionSendType).
    public enum DragPosition { None = -1, NormalizedScreen = 0, NormalizedParent = 1, Relative = 2, RelativeAnchor = 3 }

    // The game's Draggable component. Unset fields are left out, so the game's defaults apply.
    public class EzDraggable
    {
        public bool? LimitToParent;
        public float MaxDistance;
        public bool? AllowSwapping;
        public bool? DropAnywhere;
        public float DragAlpha;
        public int ParentLimitIndex;
        // Only slots with the same filter take this draggable.
        public string Filter;
        public string ParentPadding;
        public string AnchorOffset;
        public bool? KeepOnTop;
        // Set it to have the client report each move; see CommandCallbackHandler.OnDrag.
        public DragPosition PositionRPC = DragPosition.None;
        public bool MoveToAnchor;
        public bool RebuildAnchor;

        internal void Write(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "Draggable");
            if (LimitToParent.HasValue) json.Prop("limitToParent", LimitToParent.Value);
            if (MaxDistance != 0f) json.Prop("maxDistance", MaxDistance);
            if (AllowSwapping.HasValue) json.Prop("allowSwapping", AllowSwapping.Value);
            if (DropAnywhere.HasValue) json.Prop("dropAnywhere", DropAnywhere.Value);
            if (DragAlpha != 0f) json.Prop("dragAlpha", DragAlpha);
            if (ParentLimitIndex != 0) json.Prop("parentLimitIndex", ParentLimitIndex);
            if (!string.IsNullOrEmpty(Filter)) json.Prop("filter", Filter);
            if (!string.IsNullOrEmpty(ParentPadding)) json.Prop("parentPadding", ParentPadding);
            if (!string.IsNullOrEmpty(AnchorOffset)) json.Prop("anchorOffset", AnchorOffset);
            if (KeepOnTop.HasValue) json.Prop("keepOnTop", KeepOnTop.Value);
            if (PositionRPC != DragPosition.None) json.PropRaw("positionRPC", PositionRPC.ToString());
            if (MoveToAnchor) json.Prop("moveToAnchor", true);
            if (RebuildAnchor) json.Prop("rebuildAnchor", true);
            json.EndObject();
        }
    }

    // One drop the client reported: what was dragged from which slot, and what it swapped with, if anything.
    public readonly struct EzDrop
    {
        public readonly string Dragged, DraggedSlot, Swapped, SwappedSlot;

        public EzDrop(string dragged, string draggedSlot, string swapped, string swappedSlot)
        {
            Dragged = dragged; DraggedSlot = draggedSlot; Swapped = swapped; SwappedSlot = swappedSlot;
        }
    }

    // Hands the game's drag and drop reports to the plugins that asked for them, by element name prefix.
    internal static class DragEvents
    {
        internal sealed class Listener
        {
            public string Prefix;
            public Action<BasePlayer, string, Vector3, DragPosition> OnMove;
            public Action<BasePlayer, EzDrop> OnDrop;
            public string Owner;
        }

        private static readonly List<Listener> Listeners = new List<Listener>();

        internal static void Add(Listener listener)
        {
            Listeners.RemoveAll(l => l.Owner == listener.Owner && l.Prefix == listener.Prefix && (l.OnMove != null) == (listener.OnMove != null));
            Listeners.Add(listener);
        }

        internal static void RemoveOwner(string owner) => Listeners.RemoveAll(l => l.Owner == owner);

        internal static void Moved(BasePlayer player, string name, Vector3 position, int type)
        {
            if (player == null || name == null) return;
            foreach (Listener l in Listeners.ToArray())
                if (l.OnMove != null && name.StartsWith(l.Prefix, StringComparison.Ordinal))
                    Run(l, () => l.OnMove(player, name, position, (DragPosition)type));
        }

        internal static void Dropped(BasePlayer player, EzDrop drop)
        {
            if (player == null || drop.Dragged == null) return;
            foreach (Listener l in Listeners.ToArray())
                if (l.OnDrop != null && (drop.Dragged.StartsWith(l.Prefix, StringComparison.Ordinal) || (drop.Swapped != null && drop.Swapped.StartsWith(l.Prefix, StringComparison.Ordinal))))
                    Run(l, () => l.OnDrop(player, drop));
        }

        private static void Run(Listener l, Action action)
        {
            try { action(); }
            catch (Exception ex) { Interface.Oxide.LogException($"[{l.Owner}] UI drag callback for '{l.Prefix}' failed", ex); }
        }
    }
}
