// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;

namespace EZPZ.UI
{
    internal readonly struct PendingCallback
    {
        public readonly CommandCallbackHandler Handler;
        public readonly string Name;
        public readonly Action<ConsoleSystem.Arg> Action;

        public PendingCallback(CommandCallbackHandler handler, string name, Action<ConsoleSystem.Arg> action)
        {
            Handler = handler; Name = name; Action = action;
        }
    }

    // One CUI element. Containers are built with a fluent chain and sent with EzUI.Show.
    // Every container belongs to a root, and the root keeps its elements in creation order,
    // which is also the order the client creates them in (parents before children).
    public class BaseContainer
    {
        public string Name { get; set; }

        internal string ParentName;
        internal BaseContainer Root;
        internal List<BaseContainer> Elements;
        internal Anchor Anchor;
        internal Offset Offset;
        internal bool DestroyFirst;
        internal float FadeOutTime;
        internal OutlineComponent Outline;
        internal CountdownComponent Countdown;
        internal string TooltipText;
        internal bool Cursor;
        internal bool Keyboard;
        internal List<PendingCallback> Callbacks;

        internal StylePreset Preset;

        public BaseContainer RootContainer => Root;

        // The preset that EzPrefab pieces placed in this window use when they aren't given one.
        public StylePreset StylePreset => Root?.Preset;

        public BaseContainer WithStylePreset(StylePreset preset)
        {
            if (Root != null) Root.Preset = preset;
            return this;
        }

        protected BaseContainer() { }

        internal void InitRoot(string name, string parent, Anchor anchor, Offset offset)
        {
            UnnamedRoot = string.IsNullOrEmpty(name);
            Name = UnnamedRoot ? NewName() : name;
            ParentName = parent;
            Anchor = anchor;
            Offset = offset;
            Root = this;
            Elements = new List<BaseContainer>(32) { this };
        }

        internal void InitChild(BaseContainer parent, Anchor anchor, Offset offset)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent), "A child container needs a parent. Create the window with Create(name, layer, anchor, offset) first.");
            Name = NewName();
            ParentName = parent.Name;
            Anchor = anchor;
            Offset = offset;
            Root = parent.Root;
            Root.Elements.Add(this);
        }

        public static BaseContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            BaseContainer c = new BaseContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static BaseContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            BaseContainer c = new BaseContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static BaseContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            BaseContainer c = new BaseContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        // 64 random bits are plenty to keep names unique on one client and use half the bytes of a GUID.
        [ThreadStatic] private static Random _random;
        private static readonly char[] HexDigits = "0123456789abcdef".ToCharArray();

        internal static string NewName()
        {
            Random random = _random ??= new Random(Guid.NewGuid().GetHashCode());
            char[] chars = new char[16];
            for (int i = 0; i < 16; i++) chars[i] = HexDigits[random.Next(16)];
            return new string(chars);
        }

        public BaseContainer WithChildren(Action<BaseContainer> children)
        {
            children?.Invoke(this);
            return this;
        }

        public BaseContainer WithName(string name)
        {
            if (string.IsNullOrEmpty(name)) return this;
            // Keep any children and close buttons that were already pointed at the old name.
            if (Root?.Elements != null)
                foreach (BaseContainer e in Root.Elements)
                {
                    if (e != this && e.ParentName == Name) e.ParentName = name;
                    if (e is ButtonContainer b && b.Close == Name) b.Close = name;
                }
            if (this == Root) UnnamedRoot = false;
            Name = name;
            return this;
        }

        public BaseContainer WithParent(string parent)
        {
            ParentName = parent;
            return this;
        }

        public BaseContainer WithParent(Layer layer) => WithParent(Names.Of(layer));

        public BaseContainer WithParent(BaseContainer parent) => WithParent(parent?.Name);

        public BaseContainer WithAnchor(Anchor anchor)
        {
            Anchor = anchor;
            return this;
        }

        public BaseContainer WithOffset(Offset offset)
        {
            Offset = offset;
            return this;
        }

        public BaseContainer WithFadeOut(float seconds)
        {
            FadeOutTime = seconds;
            return this;
        }

        // Gives every element in this window the fade, unless an element sets its own with WithFadeIn or
        // WithFadeOut. Call it on the window (any element of it works). Close the window with
        // EzUI.DestroyAll so each part plays its fade out; in-place updates never replay a fade.
        public BaseContainer WithFade(EzFade fade)
        {
            if (Root != null) Root.Fade = fade;
            return this;
        }

        internal EzFade Fade;

        // Hides this window while the player is dead and brings it back once they are alive and awake
        // again, so nothing shows on the death screen. Without onRestore the window comes back exactly
        // as last shown; patches sent with EzUI.Update are not replayed, so a window whose values change
        // (a health bar) should pass onRestore and draw itself fresh. Showing it while the player is
        // dead keeps it for later instead of sending it. Call it on the window.
        public BaseContainer HideOnDeath(Action<BasePlayer> onRestore = null)
        {
            if (Root == null) return this;
            Root.KeepOnDeath = true;
            Root.OnRestore = onRestore;
            return this;
        }

        // Sends the window once more a moment after showing it. Text in a window opened from chat can
        // render soft while the chat box closes; the second send renders it crisp. Call it on the window.
        public BaseContainer RedrawOnce(float delay = 0.3f)
        {
            if (Root != null) Root.RedrawDelay = Math.Max(0.05f, delay);
            return this;
        }

        // Turns off the automatic text redraw for this window (see Text in the docs): a moment after a
        // window is first shown, its text is touched once so it renders crisp. Call it on the window.
        public BaseContainer NoAutoRedraw()
        {
            if (Root != null) Root.NoRedraw = true;
            return this;
        }

        internal bool KeepOnDeath;
        internal Action<BasePlayer> OnRestore;
        internal float RedrawDelay;
        internal bool NoRedraw;

        internal void WriteFadeIn(Json json, float own)
        {
            float seconds = own > 0f ? own : Root?.Fade.In ?? 0f;
            if (seconds > 0f) json.Prop("fadeIn", seconds);
        }

        private float FadeOutSeconds()
        {
            if (FadeOutTime > 0f) return FadeOutTime;
            EzFade fade = Root?.Fade ?? default;
            return this is TextBase && fade.TextOut > 0f ? fade.TextOut : fade.Out;
        }

        // Removes the previous copy of this element on the client before drawing the new one.
        public BaseContainer DestroyExisting()
        {
            DestroyFirst = true;
            return this;
        }

        public BaseContainer NeedsCursor()
        {
            Cursor = true;
            return this;
        }

        public BaseContainer NeedsKeyboard()
        {
            Keyboard = true;
            return this;
        }

        public BaseContainer WithOutline(OutlineComponent outline)
        {
            Outline = outline;
            return this;
        }

        // Text shown in the game's tooltip box while the mouse is over this element.
        public BaseContainer WithTooltip(string text)
        {
            TooltipText = text;
            return this;
        }

        public BaseContainer WithCountdown(CountdownComponent countdown)
        {
            Countdown = countdown;
            return this;
        }

        // Lets the player drag this element with the mouse (see EzDraggable). The window needs the cursor.
        public BaseContainer WithDraggable(EzDraggable draggable = null)
        {
            Draggable = draggable ?? new EzDraggable();
            return this;
        }

        // Makes this element a place draggable elements can be dropped on. filter, when given, only
        // takes draggables with the same filter.
        public BaseContainer WithSlot(string filter = null)
        {
            SlotFilter = filter ?? string.Empty;
            return this;
        }

        // Shows the window at the player's own UI size (see EzScale). Call it on the window.
        public BaseContainer ScaleForPlayer()
        {
            if (Root != null) Root.Scalable = true;
            return this;
        }

        internal EzDraggable Draggable;
        internal string SlotFilter;
        internal bool Scalable;

        // A window created without a name, so it got a random one; the once-per-window checks skip it.
        internal bool UnnamedRoot;

        // Lays out one page of items with the given layout group and calls create for each one with
        // the item's index in the full list, the item, this container, and the cell's anchor and offset.
        public BaseContainer WithLayoutGroup<TLayout, T>(TLayout layout, List<T> items, int page, Action<int, T, BaseContainer, Anchor, Offset> create) where TLayout : BaseLayoutGroup
        {
            if (layout == null || items == null || create == null) return this;
            layout.RecalculateSize();
            int perPage = Math.Max(1, layout.PerPage);
            // long so a huge page number from a player's command cannot overflow into a negative index.
            long start = (long)Math.Max(0, page) * perPage;
            if (start >= items.Count) return this;
            int s = (int)start;
            int end = (int)Math.Min(items.Count, start + perPage);
            for (int i = s; i < end; i++)
            {
                layout.Evaluate(i - s, out Anchor anchor, out Offset offset);
                create(i, items[i], this, anchor, offset);
            }
            return this;
        }

        public BaseContainer WithLayoutGroup<TLayout, T>(TLayout layout, T[] items, int page, Action<int, T, BaseContainer, Anchor, Offset> create) where TLayout : BaseLayoutGroup
            => WithLayoutGroup(layout, items == null ? null : new List<T>(items), page, create);

        public BaseContainer WithLayoutGroup<TLayout, T>(TLayout layout, IEnumerable<T> items, int page, Action<int, T, BaseContainer, Anchor, Offset> create) where TLayout : BaseLayoutGroup
            => WithLayoutGroup(layout, items as List<T> ?? (items == null ? null : new List<T>(items)), page, create);

        internal void AddCallback(CommandCallbackHandler handler, string name, Action<ConsoleSystem.Arg> action)
        {
            (Root.Callbacks ??= new List<PendingCallback>()).Add(new PendingCallback(handler, name, action));
        }

        // The element's own visual component (image, text, button...). Plain containers have none.
        internal virtual void WriteGraphic(Json json) { }

        internal void Write(Json json)
        {
            json.BeginObject();
            json.Prop("name", Name);
            json.Prop("parent", ParentName);
            if (DestroyFirst) json.Prop("destroyUi", Name);
            float fadeOut = FadeOutSeconds();
            if (fadeOut > 0f) json.Prop("fadeOut", fadeOut);
            json.BeginArray("components");

            json.BeginObject();
            json.PropRaw("type", "RectTransform");
            string min = Anchor.MinString, max = Anchor.MaxString;
            if (min != "0 0") json.PropRaw("anchormin", min);
            if (max != "1 1") json.PropRaw("anchormax", max);
            float scale = json.Scale;
            if (Offset.Min.x != 0f || Offset.Min.y != 0f) json.PropVector("offsetmin", Offset.Min.x * scale, Offset.Min.y * scale);
            json.PropVector("offsetmax", Offset.Max.x * scale, Offset.Max.y * scale);
            json.EndObject();

            bool hasGraphic = WritesGraphic;
            if (hasGraphic) WriteGraphic(json);
            if (hasGraphic) Outline?.Write(json);
            if (hasGraphic) Countdown?.Write(json);
            if (!string.IsNullOrEmpty(TooltipText)) { json.BeginObject(); json.PropRaw("type", "Tooltip"); json.Prop("text", TooltipText); json.EndObject(); }
            if (Cursor) { json.BeginObject(); json.PropRaw("type", "NeedsCursor"); json.EndObject(); }
            if (Keyboard) { json.BeginObject(); json.PropRaw("type", "NeedsKeyboard"); json.EndObject(); }
            Draggable?.Write(json);
            if (SlotFilter != null) { json.BeginObject(); json.PropRaw("type", "Slot"); if (SlotFilter.Length > 0) json.Prop("filter", SlotFilter); json.EndObject(); }

            json.EndArray();
            json.EndObject();
            WriteAfter(json);
        }

        // False when the element draws itself as extra elements after its own (see TextContainer.SplitLines).
        internal virtual bool WritesGraphic => true;

        // Extra elements written right after this one, as its children.
        internal virtual void WriteAfter(Json json) { }
    }
}
