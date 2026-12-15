// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Globalization;
#if FERRITE
using Ferrite;
#else
using UnityEngine;
#endif

namespace EZPZ.UI
{
    // A UI color. Color.DEFAULT means "not set", and an unset color is left out of the JSON so the
    // client uses its own default (white for images and text).
    public struct Color : IEquatable<Color>
    {
        public float R, G, B, A;

        public static readonly Color DEFAULT = new Color(-1f, -1f, -1f, -1f);
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
        public static readonly Color Black = new Color(0f, 0f, 0f, 1f);
        public static readonly Color White = new Color(1f, 1f, 1f, 1f);
        public static readonly Color Gray = new Color(0.5f, 0.5f, 0.5f, 1f);
        public static readonly Color DarkGray = new Color(0.25f, 0.25f, 0.25f, 1f);
        public static readonly Color LightGray = new Color(0.75f, 0.75f, 0.75f, 1f);
        public static readonly Color VeryDarkGray = new Color(0.1f, 0.1f, 0.1f, 1f);
        public static readonly Color Red = new Color(1f, 0f, 0f, 1f);
        public static readonly Color DarkRed = new Color(0.5f, 0f, 0f, 1f);
        public static readonly Color Green = new Color(0f, 1f, 0f, 1f);
        public static readonly Color DarkGreen = new Color(0f, 0.5f, 0f, 1f);
        public static readonly Color Blue = new Color(0f, 0f, 1f, 1f);
        public static readonly Color DarkBlue = new Color(0f, 0f, 0.5f, 1f);
        public static readonly Color Yellow = new Color(1f, 1f, 0f, 1f);
        public static readonly Color Cyan = new Color(0f, 1f, 1f, 1f);
        public static readonly Color Magenta = new Color(1f, 0f, 1f, 1f);
        public static readonly Color Orange = new Color(1f, 0.5f, 0f, 1f);
        public static readonly Color Purple = new Color(0.5f, 0f, 0.5f, 1f);
        public static readonly Color Gold = new Color(1f, 0.843f, 0f, 1f);

        public Color(float r, float g, float b, float a = 1f)
        {
            R = r; G = g; B = b; A = a;
        }

        public Color(int r, int g, int b, float a) : this(r / 255f, g / 255f, b / 255f, a) { }

        // "RRGGBB" or "RRGGBBAA", with or without a leading #.
        public Color(string hex) : this(hex, -1f) { }

        public Color(string hex, float alpha)
        {
            R = G = B = 0f;
            A = 1f;
            if (string.IsNullOrEmpty(hex))
            {
                if (alpha >= 0f) A = alpha;
                return;
            }
            int start = hex[0] == '#' ? 1 : 0;
            int length = hex.Length - start;
            if (length >= 6)
            {
                R = Hex(hex, start) / 255f;
                G = Hex(hex, start + 2) / 255f;
                B = Hex(hex, start + 4) / 255f;
                if (length >= 8) A = Hex(hex, start + 6) / 255f;
            }
            if (alpha >= 0f) A = alpha;
        }

        private static int Hex(string s, int i) => (Nibble(s[i]) << 4) | Nibble(s[i + 1]);

        private static int Nibble(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return 0;
        }

        public bool IsDefault => R < 0f;

        public bool Equals(Color other) => R == other.R && G == other.G && B == other.B && A == other.A;
        public override bool Equals(object obj) => obj is Color c && Equals(c);
        public override int GetHashCode() => (R, G, B, A).GetHashCode();
        public static bool operator ==(Color a, Color b) => a.Equals(b);
        public static bool operator !=(Color a, Color b) => !a.Equals(b);

        public override string ToString() => IsDefault ? string.Empty : Json.Floats(R, G, B, A);

        // "hex" gives RRGGBB, "hexa" gives RRGGBBAA, anything else the CUI form "r g b a".
        public string ToString(string format)
        {
            if (format == "hex" || format == "hexa")
            {
                string s = Byte(R).ToString("X2") + Byte(G).ToString("X2") + Byte(B).ToString("X2");
                return format == "hexa" ? s + Byte(A).ToString("X2") : s;
            }
            return ToString();
        }

        private static int Byte(float v) => Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

#if FERRITE
        public static implicit operator Ferrite.Color(Color c) => c.IsDefault ? new Ferrite.Color(1f, 1f, 1f, 1f) : new Ferrite.Color(c.R, c.G, c.B, c.A);
        public static implicit operator Color(Ferrite.Color c) => new Color(c.r, c.g, c.b, c.a);
#else
        public static implicit operator UnityEngine.Color(Color c) => c.IsDefault ? UnityEngine.Color.white : new UnityEngine.Color(c.R, c.G, c.B, c.A);
        public static implicit operator Color(UnityEngine.Color c) => new Color(c.r, c.g, c.b, c.a);
#endif
        public static implicit operator Color(string hex) => new Color(hex);
    }

    // Where a rect hangs from its parent, as fractions of the parent's size (0 0 is bottom left).
    public struct Anchor
    {
        public Vector2 Min, Max;
        internal string MinText, MaxText;
        private Vector2 _textMin, _textMax;

        public static readonly Anchor TopLeft = new Anchor(0f, 1f, 0f, 1f);
        public static readonly Anchor TopCenter = new Anchor(0.5f, 1f, 0.5f, 1f);
        public static readonly Anchor TopRight = new Anchor(1f, 1f, 1f, 1f);
        public static readonly Anchor CenterLeft = new Anchor(0f, 0.5f, 0f, 0.5f);
        public static readonly Anchor Center = new Anchor(0.5f, 0.5f, 0.5f, 0.5f);
        public static readonly Anchor CenterRight = new Anchor(1f, 0.5f, 1f, 0.5f);
        public static readonly Anchor BottomLeft = new Anchor(0f, 0f, 0f, 0f);
        public static readonly Anchor BottomCenter = new Anchor(0.5f, 0f, 0.5f, 0f);
        public static readonly Anchor BottomRight = new Anchor(1f, 0f, 1f, 0f);
        public static readonly Anchor FullStretch = new Anchor(0f, 0f, 1f, 1f);
        public static readonly Anchor TopStretch = new Anchor(0f, 1f, 1f, 1f);
        public static readonly Anchor HorizontalCenterStretch = new Anchor(0f, 0.5f, 1f, 0.5f);
        [Obsolete("Misspelled; use HorizontalCenterStretch.")]
        public static readonly Anchor HoriztonalCenterStretch = HorizontalCenterStretch;
        public static readonly Anchor BottomStretch = new Anchor(0f, 0f, 1f, 0f);
        public static readonly Anchor LeftStretch = new Anchor(0f, 0f, 0f, 1f);
        public static readonly Anchor VerticalCenterStretch = new Anchor(0.5f, 0f, 0.5f, 1f);
        public static readonly Anchor RightStretch = new Anchor(1f, 0f, 1f, 1f);

        public Anchor(float xMin, float yMin, float xMax, float yMax) : this(new Vector2(xMin, yMin), new Vector2(xMax, yMax)) { }

        public Anchor(Vector2 min, Vector2 max)
        {
            Min = min;
            Max = max;
            MinText = Json.Floats(min.x, min.y);
            MaxText = Json.Floats(max.x, max.y);
            _textMin = min;
            _textMax = max;
        }

        // The text made at construction, unless Min or Max were changed since.
        internal string MinString => MinText != null && Min.x == _textMin.x && Min.y == _textMin.y ? MinText : Json.Floats(Min.x, Min.y);
        internal string MaxString => MaxText != null && Max.x == _textMax.x && Max.y == _textMax.y ? MaxText : Json.Floats(Max.x, Max.y);

        public override string ToString() => MinString + " " + MaxString;
    }

    // Pixel offsets from the anchor points (at the 1280x720 reference scale).
    public struct Offset
    {
        public Vector2 Min, Max;

        public static readonly Offset zero = new Offset(0f, 0f, 0f, 0f);
        public static readonly Offset Default = zero;
        public static readonly Offset Reference = new Offset(-640f, -360f, 640f, 360f);

        public Offset(float xMin, float yMin, float xMax, float yMax)
        {
            Min = new Vector2(xMin, yMin);
            Max = new Vector2(xMax, yMax);
        }

        public Offset(Vector2 min, Vector2 max)
        {
            Min = min;
            Max = max;
        }

        // A width by height box centered on the anchor.
        public Offset(float width, float height) : this(-width * 0.5f, -height * 0.5f, width * 0.5f, height * 0.5f) { }

        public float Width => Max.x - Min.x;
        public float Height => Max.y - Min.y;

        public static implicit operator Offset(Area a) => new Offset(a.Left, a.Bottom, a.Right, a.Top);
        public static Offset operator +(Offset a, Offset b) => new Offset(a.Min + b.Min, a.Max + b.Max);
        public static Offset operator -(Offset a, Offset b) => new Offset(a.Min - b.Min, a.Max - b.Max);
        public static Offset operator *(Offset a, float f) => new Offset(a.Min * f, a.Max * f);
        public static Offset operator /(Offset a, float f) => new Offset(a.Min / f, a.Max / f);

        public override string ToString() => Json.Floats(Min.x, Min.y) + " " + Json.Floats(Max.x, Max.y);
    }

    // A rectangle in offset space, used by the layout groups.
    public struct Area
    {
        public float Left, Right, Bottom, Top;

        public static readonly Area full = new Area(-640f, -360f, 640f, 360f);

        public Area(float left, float bottom, float right, float top)
        {
            Left = left; Bottom = bottom; Right = right; Top = top;
        }

        public Area(float width, float height) : this(-width * 0.5f, -height * 0.5f, width * 0.5f, height * 0.5f) { }

        public float Width => Right - Left;
        public float Height => Top - Bottom;

        public static implicit operator Area(Offset o) => new Area(o.Min.x, o.Min.y, o.Max.x, o.Max.y);
        public static Area operator +(Area a, Area b) => new Area(a.Left + b.Left, a.Bottom + b.Bottom, a.Right + b.Right, a.Top + b.Top);
        public static Area operator -(Area a, Area b) => new Area(a.Left - b.Left, a.Bottom - b.Bottom, a.Right - b.Right, a.Top - b.Top);
        public static Area operator *(Area a, float f) => new Area(a.Left * f, a.Bottom * f, a.Right * f, a.Top * f);
        public static Area operator /(Area a, float f) => new Area(a.Left / f, a.Bottom / f, a.Right / f, a.Top / f);
    }

    public struct Padding
    {
        public float Left, Right, Bottom, Top;

        public static readonly Padding zero = new Padding(0f, 0f, 0f, 0f);

        public Padding(float left, float top, float right, float bottom)
        {
            Left = left; Top = top; Right = right; Bottom = bottom;
        }

        public float Horizontal => Left + Right;
        public float Vertical => Top + Bottom;
    }

    public struct Spacing
    {
        public float Horizontal, Vertical;

        public static readonly Spacing zero = new Spacing(0f, 0f);

        public Spacing(float horizontal, float vertical)
        {
            Horizontal = horizontal; Vertical = vertical;
        }
    }

    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight, Centered }

    public enum Axis { Horizontal, Vertical }

    public enum Layer { Overall, Overlay, Hud, HudMenu, Under, Inventory, Crafting, Contacts, Clans, TechTree, Map }

    public enum Font { RobotoCondensedBold, RobotoCondensedRegular, DroidSansMono, PermanentMarker, PressStart2PRegular }

    internal static class Names
    {
        private static readonly string[] Layers = { "Overall", "Overlay", "Hud", "Hud.Menu", "Under", "Inventory", "Crafting", "Contacts", "Clans", "TechTree", "Map" };
        private static readonly string[] Fonts = { "robotocondensed-bold.ttf", "robotocondensed-regular.ttf", "droidsansmono.ttf", "permanentmarker.ttf", "pressstart2p-regular.ttf" };

        public static string Of(Layer layer) => (uint)layer < (uint)Layers.Length ? Layers[(int)layer] : "Overall";
        public static string Of(Font font) => (uint)font < (uint)Fonts.Length ? Fonts[(int)font] : Fonts[0];
    }
}
