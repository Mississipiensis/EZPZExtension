// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

namespace EZPZ.UI
{
    // The screen points the game's own HUD hangs from. UI placed next to vanilla HUD must hang from the
    // same point with fixed offsets: CUI is laid out on a 1280x720 canvas that grows taller on 16:10 or
    // 4:3 screens, so a fractional anchor drifts away from the hotbar while an edge anchor stays put.
    public enum HudEdge
    {
        Hotbar,       // bottom center, where the belt sits
        Compass,      // top center
        Vitals,       // bottom right, health, food and water
        Chat,         // bottom left
        TopLeft,
        TopRight,
        Center,
    }

    // Where an element goes: the anchor point and the offsets from it.
    public readonly struct HudPlace
    {
        public readonly Anchor Anchor;
        public readonly Offset Offset;

        public HudPlace(Anchor anchor, Offset offset)
        {
            Anchor = anchor;
            Offset = offset;
        }
    }

    // Places HUD elements the way that looks the same on every screen size and shape.
    //
    //   HudPlace place = EzHud.Place(HudEdge.Hotbar, -100f, 90f, 200f, 12f); // a bar above the belt
    //   ImageContainer.Create("hb", Layer.Hud, place.Anchor, place.Offset);
    public static class EzHud
    {
        // The anchor point (as fractions of the screen) for each edge.
        public static Anchor AnchorOf(HudEdge edge)
        {
            switch (edge)
            {
                case HudEdge.Hotbar: return Anchor.BottomCenter;
                case HudEdge.Compass: return Anchor.TopCenter;
                case HudEdge.Vitals: return Anchor.BottomRight;
                case HudEdge.Chat: return Anchor.BottomLeft;
                case HudEdge.TopLeft: return Anchor.TopLeft;
                case HudEdge.TopRight: return Anchor.TopRight;
                default: return Anchor.Center;
            }
        }

        // A box whose bottom left corner is x, y away from the edge point, in 1280x720 units
        // (right and up are positive), width by height in size.
        public static HudPlace Place(HudEdge edge, float x, float y, float width, float height)
            => new HudPlace(AnchorOf(edge), new Offset(x, y, x + width, y + height));

        // Converts a box given as screen fractions (the old way, 0 to 1 on each axis, as most plugins'
        // configs have it) to the same spot hung from an edge. On a 16:9 screen it looks identical.
        public static HudPlace FromFractions(HudEdge edge, float xMin, float yMin, float xMax, float yMax)
        {
            Anchor point = AnchorOf(edge);
            float ex = point.Min.x, ey = point.Min.y;
            return new HudPlace(point, new Offset(
                Round((xMin - ex) * 1280f), Round((yMin - ey) * 720f),
                Round((xMax - ex) * 1280f), Round((yMax - ey) * 720f)));
        }

        // Converts an element given as a fractional anchor plus offsets to the same spot hung from an edge.
        public static HudPlace FromFractions(HudEdge edge, Anchor anchor, Offset offset)
        {
            HudPlace box = FromFractions(edge, anchor.Min.x, anchor.Min.y, anchor.Max.x, anchor.Max.y);
            return new HudPlace(box.Anchor, box.Offset + offset);
        }

        // Whole offsets keep text crisp.
        private static float Round(float value) => (float)System.Math.Round(value);
    }
}
