// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

namespace EZPZ.UI
{
    // A scrolling area. Children created under it go into its content, which can be taller (or wider)
    // than the area itself; the player scrolls it with the mouse wheel or the scrollbar.
    //
    //   ScrollContainer list = ScrollContainer.Create(window, Anchor.FullStretch, new Offset(10f, 10f, -10f, -40f))
    //       .Vertical(rows * 32f);                       // content 32 per row tall
    //   for (int i = 0; i < rows; i++)
    //       TextContainer.Create(list, Anchor.TopStretch, new Offset(0f, -32f * (i + 1), -12f, -32f * i)).WithText(names[i]);
    public class ScrollContainer : BaseContainer
    {
        public enum Movement { Clamped, Elastic, Unrestricted }

        internal bool ScrollsVertically = true, ScrollsHorizontally;
        internal float ContentHeight, ContentWidth;
        internal Movement MovementType = Movement.Clamped;
        internal float Elasticity = 0.1f, Deceleration = 0.135f, Sensitivity = 20f;
        internal bool Inertia = true;
        internal float StartPosition = 1f;
        internal Scrollbar VerticalBar = Scrollbar.Default, HorizontalBar;

        public static new ScrollContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            ScrollContainer c = new ScrollContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static new ScrollContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            ScrollContainer c = new ScrollContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static new ScrollContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            ScrollContainer c = new ScrollContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        // Scrolls up and down through content of this height. Children hang from the content's top.
        public ScrollContainer Vertical(float contentHeight)
        {
            ScrollsVertically = true;
            ScrollsHorizontally = false;
            ContentHeight = contentHeight;
            return this;
        }

        // Scrolls sideways through content of this width. Children hang from the content's left.
        public ScrollContainer Horizontal(float contentWidth)
        {
            ScrollsVertically = false;
            ScrollsHorizontally = true;
            ContentWidth = contentWidth;
            HorizontalBar ??= Scrollbar.Default;
            VerticalBar = null;
            return this;
        }

        public ScrollContainer WithMovement(Movement movement, float elasticity = 0.1f) { MovementType = movement; Elasticity = elasticity; return this; }
        public ScrollContainer WithInertia(bool inertia, float deceleration = 0.135f) { Inertia = inertia; Deceleration = deceleration; return this; }
        public ScrollContainer WithSensitivity(float sensitivity) { Sensitivity = sensitivity; return this; }
        // Where it starts: 1 is the start (top, or left), 0 the end (bottom, or right).
        public ScrollContainer StartAt(float position) { StartPosition = position; return this; }
        // The scrollbar for the scrolling direction; null hides it.
        public ScrollContainer WithScrollbar(Scrollbar bar)
        {
            if (ScrollsHorizontally) HorizontalBar = bar; else VerticalBar = bar;
            return this;
        }

        internal override void WriteGraphic(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.ScrollView");
            json.Key("contentTransform");
            json.BeginObject();
            if (ScrollsHorizontally)
            {
                json.PropRaw("anchormin", "0 0");
                json.PropRaw("anchormax", "0 1");
                json.PropRaw("offsetmin", "0 0");
                json.PropVector("offsetmax", ContentWidth * json.Scale, 0f);
            }
            else
            {
                json.PropRaw("anchormin", "0 1");
                json.PropRaw("anchormax", "1 1");
                json.PropVector("offsetmin", 0f, -ContentHeight * json.Scale);
                json.PropRaw("offsetmax", "0 0");
            }
            json.EndObject();
            json.Prop("horizontal", ScrollsHorizontally);
            json.Prop("vertical", ScrollsVertically);
            json.PropRaw("movementType", MovementType.ToString());
            json.Prop("elasticity", Elasticity);
            json.Prop("inertia", Inertia);
            json.Prop("decelerationRate", Deceleration);
            json.Prop("scrollSensitivity", Sensitivity);
            if (ScrollsVertically) json.Prop("verticalNormalizedPosition", StartPosition);
            // Unity counts sideways from the left, so 1 (the start) is written as 0.
            else json.Prop("horizontalNormalizedPosition", 1f - StartPosition);
            if (VerticalBar != null && ScrollsVertically) { json.Key("verticalScrollbar"); VerticalBar.Write(json); }
            if (HorizontalBar != null && ScrollsHorizontally) { json.Key("horizontalScrollbar"); HorizontalBar.Write(json); }
            json.EndObject();
        }
    }

    // How a scroll area's scrollbar looks.
    public class Scrollbar
    {
        public static Scrollbar Default => new Scrollbar();

        public bool AutoHide = true;
        public bool Invert;
        public float Size = 6f;
        public string HandleSprite = Sprites.Background_Rounded, TrackSprite = Sprites.Background_Rounded;
        public Color HandleColor = new Color(1f, 1f, 1f, 0.35f);
        public Color HighlightColor = new Color(1f, 1f, 1f, 0.5f);
        public Color PressedColor = new Color(1f, 1f, 1f, 0.6f);
        public Color TrackColor = new Color(0f, 0f, 0f, 0.25f);

        internal void Write(Json json)
        {
            json.BeginObject();
            json.Prop("invert", Invert);
            json.Prop("autoHide", AutoHide);
            json.Prop("handleSprite", HandleSprite);
            json.Prop("size", Size * json.Scale);
            json.PropColor("handleColor", HandleColor);
            json.PropColor("highlightColor", HighlightColor);
            json.PropColor("pressedColor", PressedColor);
            json.Prop("trackSprite", TrackSprite);
            json.PropColor("trackColor", TrackColor);
            json.EndObject();
        }
    }
}
