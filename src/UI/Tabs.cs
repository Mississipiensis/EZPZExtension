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
    // Tabs that switch without redrawing anything. Every view is drawn once when the window opens, each
    // in its own holder; the hidden ones wait off screen. A click moves the holders and recolors the tab
    // buttons with one in-place update, so nothing flashes.
    //
    //   EzTabs tabs = EzTabs.Create("shop", window, _callbacks, Anchor.FullStretch, new Offset(10f, 10f, -10f, -50f))
    //       .Tab("weapons", "Weapons", Anchor.TopLeft, new Offset(10f, -40f, 110f, -10f), view => DrawWeapons(view))
    //       .Tab("armor", "Armor", Anchor.TopLeft, new Offset(115f, -40f, 215f, -10f), view => DrawArmor(view));
    //   tabs.Build(player, "weapons");
    //   EzUI.Show(player, window);
    public sealed class EzTabs
    {
        private sealed class TabInfo
        {
            public string Key, Given, Label;
            public Anchor ButtonAnchor;
            public Offset ButtonOffset;
            public Action<BaseContainer> Draw;
        }

        private readonly string _id;
        private readonly BaseContainer _window;
        private readonly CommandCallbackHandler _callbacks;
        private readonly Anchor _contentAnchor;
        private readonly Offset _contentOffset;
        private readonly List<TabInfo> _tabs = new List<TabInfo>();

        public Color ActiveColor = new Color(0.36f, 0.45f, 0.24f, 1f);
        public Color IdleColor = new Color(1f, 1f, 1f, 0.1f);
        public Style ButtonText = new Style { FontColor = new Color(1f, 1f, 1f, 0.9f), FontSize = 13, Alignment = TextAnchor.MiddleCenter };

        // Called after a switch, with the player and the new tab's key.
        public Action<BasePlayer, string> OnSwitch;

        // Which tab each player has open, per set of tabs.
        private static readonly Dictionary<string, string> Open = new Dictionary<string, string>();

        // Off screen, where hidden views wait.
        private const float Parked = 5000f;

        private EzTabs(string id, BaseContainer window, CommandCallbackHandler callbacks, Anchor contentAnchor, Offset contentOffset)
        {
            _id = id;
            _window = window;
            _callbacks = callbacks;
            _contentAnchor = contentAnchor;
            _contentOffset = contentOffset;
        }

        // id names this set of tabs; it is part of every element name, so use one per window.
        public static EzTabs Create(string id, BaseContainer window, CommandCallbackHandler callbacks, Anchor contentAnchor, Offset contentOffset)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("EzTabs needs an id, such as the window's name.", nameof(id));
            if (window == null) throw new ArgumentNullException(nameof(window));
            if (callbacks == null) throw new ArgumentNullException(nameof(callbacks), "EzTabs needs a CommandCallbackHandler for its buttons. Create one with new CommandCallbackHandler(this).");
            return new EzTabs(id, window, callbacks, contentAnchor, contentOffset);
        }

        public EzTabs Tab(string key, string label, Anchor buttonAnchor, Offset buttonOffset, Action<BaseContainer> draw)
        {
            _tabs.Add(new TabInfo { Key = CommandCallbackHandler.Clean(key), Given = key, Label = label, ButtonAnchor = buttonAnchor, ButtonOffset = buttonOffset, Draw = draw });
            return this;
        }

        public string HolderName(string key) => _id + ".view." + key;

        public string ButtonName(string key) => _id + ".tab." + key;

        // Adds every view's holder (first, so they never cover the buttons) and the tab buttons to the
        // window, with the given tab open. Show the window afterwards.
        public void Build(BasePlayer player, string openKey = null)
        {
            if (_tabs.Count == 0) return;
            openKey = KeyOf(openKey) ?? _tabs[0].Key;
            foreach (TabInfo tab in _tabs)
            {
                BaseContainer holder = BaseContainer.Create(_window, _contentAnchor, Place(tab.Key == openKey)).WithName(HolderName(tab.Key));
                tab.Draw?.Invoke(holder);
            }
            foreach (TabInfo tab in _tabs)
            {
                TabInfo current = tab;
                ButtonContainer button = ButtonContainer.Create(_window, tab.ButtonAnchor, tab.ButtonOffset)
                    .WithColor(tab.Key == openKey ? ActiveColor : IdleColor)
                    .WithCallback(_callbacks, arg => Switch(arg.Connection?.player as BasePlayer, current.Key), ButtonName(tab.Key));
                button.WithName(ButtonName(tab.Key));
                TextContainer.Create(button, Anchor.FullStretch, Offset.zero).WithText(tab.Label).WithStyle(ButtonText);
            }
            if (player != null) Open[player.EzId() + "/" + _id] = openKey;
        }

        // Switches the player to a tab with one in-place update.
        public bool Switch(BasePlayer player, string key)
        {
            if (player == null || string.IsNullOrEmpty(key)) return false;
            if (!MainThread.IsCurrent)
            {
                Oxide.Core.Interface.Oxide.NextTick(() => Switch(player, key));
                return true;
            }
            key = KeyOf(key);
            if (key == null) return false;
            string slot = player.EzId() + "/" + _id;
            Open.TryGetValue(slot, out string current);
            // Every tab is patched, since the window on screen may not match what was last recorded
            // (a window shown again from a kept container, for one).
            List<EzPatch> patches = new List<EzPatch>(_tabs.Count * 2);
            foreach (TabInfo tab in _tabs)
            {
                bool open = tab.Key == key;
                EzPatch place = EzPatch.Rect(HolderName(tab.Key), _contentAnchor, Place(open));
                if ((_window.Root ?? _window).Scalable) place.ScaleForPlayer();
                patches.Add(place);
                patches.Add(EzPatch.ButtonColor(ButtonName(tab.Key), open ? ActiveColor : IdleColor));
            }
            Open[slot] = key;
            bool sent = EzUI.Update(player, patches.ToArray());
            if (current != key) OnSwitch?.Invoke(player, key);
            return sent;
        }

        public static string OpenTab(BasePlayer player, string id) => player != null && Open.TryGetValue(player.EzId() + "/" + id, out string key) ? key : null;

        // The stored key of a tab, given as added (before cleaning) or as stored; null when there is no such tab.
        private string KeyOf(string key)
        {
            if (key == null) return null;
            foreach (TabInfo tab in _tabs)
                if (tab.Key == key || tab.Given == key) return tab.Key;
            return null;
        }

        internal static void Prune(HashSet<ulong> connected) => PlayerKeys.Prune(Open, connected);

        private Offset Place(bool open) => open ? _contentOffset : _contentOffset + new Offset(Parked, 0f, Parked, 0f);
    }
}
