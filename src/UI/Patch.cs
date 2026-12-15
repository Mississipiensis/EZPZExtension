// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
#if FERRITE
using Ferrite;
using Ferrite.UI;
#else
using UnityEngine;
using UnityEngine.UI;
#endif

namespace EZPZ.UI
{
    // An in-place change to an element that is already on screen, sent with "update": true so the
    // client changes only the given values instead of rebuilding the element. Make one with the
    // static helpers, chain more changes to the same element, and send any number of them in one
    // message with EzUI.Update. EzPatch.ToJson builds that message once, to send to many players.
    //
    //   EzUI.Update(player,
    //       EzPatch.Text("shop.balance", "$120", Color.White),
    //       EzPatch.ImageColor("shop.tab.2", activeColor),
    //       EzPatch.Rect("shop.bar", new Anchor(0f, 0f, 0.4f, 1f), Offset.zero));
    //
    // Changes to the same part of an element (its text, image, raw image, button, outline or rect)
    // go out together, and setting the same value twice keeps the last one. Only change parts the
    // element was drawn with: a patch for a part it doesn't have may add that part.
    public sealed class EzPatch
    {
        private const string TextType = "UnityEngine.UI.Text";
        private const string ImageType = "UnityEngine.UI.Image";
        private const string RawImageType = "UnityEngine.UI.RawImage";
        private const string ButtonType = "UnityEngine.UI.Button";
        private const string OutlineType = "UnityEngine.UI.Outline";
        private const string RectType = "RectTransform";

        private enum ValueKind { Text, Raw, Int, ULong, Float, Color, Vector }

        private struct Value
        {
            public string Key;
            public ValueKind Kind;
            public string Text;
            public long Number;
            public float X, Y;
            public Color Color;
            public bool Scaled;
        }

        private sealed class Part
        {
            public string Type;
            public readonly List<Value> Values = new List<Value>(4);
        }

        public string Name { get; }

        private readonly List<Part> _parts = new List<Part>(2);

        // Set by ScaleForPlayer: offsets and font sizes are sent at the player's UI size, like the window.
        internal bool Scalable;

        private EzPatch(string name) { Name = name; }

        // An empty patch for the named element; add changes with the With methods.
        public static EzPatch Element(string name) => new EzPatch(name);

        // For windows shown with ScaleForPlayer: sends offsets and font sizes at the player's UI size too,
        // so a moved or resized element lands where the window would have drawn it.
        public EzPatch ScaleForPlayer()
        {
            Scalable = true;
            return this;
        }

        // Sets a text element's text, and its color when one is given.
        public static EzPatch Text(string name, string text, Color? color = null) => Element(name).WithText(text, color);

        public static EzPatch TextColor(string name, Color color) => Element(name).WithTextColor(color);

        public static EzPatch ImageColor(string name, Color color) => Element(name).WithImageColor(color);

        public static EzPatch RawImageColor(string name, Color color) => Element(name).WithRawImageColor(color);

        public static EzPatch ButtonColor(string name, Color color) => Element(name).WithButtonColor(color);

        // Swaps the stored image (an id from EzImages or ImageLibrary) a raw image or image shows.
        public static EzPatch RawImagePng(string name, string png) => Element(name).WithRawImagePng(png);

        public static EzPatch ImagePng(string name, string png) => Element(name).WithImagePng(png);

        // Patches the labels of a text drawn with SplitLines(lines): line i of text goes to "<name>.line<i>",
        // padded with empty lines or with extra text joined onto the last, so it matches what was drawn.
        public static EzPatch[] Lines(string name, string text, int lines, Color? color = null)
        {
            string[] parts = TextContainer.LinesOf(text, Math.Max(1, lines));
            EzPatch[] patches = new EzPatch[parts.Length];
            for (int i = 0; i < parts.Length; i++) patches[i] = Text(name + ".line" + i, parts[i], color);
            return patches;
        }

        // Moves or resizes an element; all four values are sent, so nothing is left from before.
        public static EzPatch Rect(string name, Anchor anchor, Offset offset) => Element(name).WithRect(anchor, offset);

        // The same, turned by degrees (counterclockwise) around the element's middle.
        public static EzPatch Rect(string name, Anchor anchor, Offset offset, float rotation) => Element(name).WithRect(anchor, offset, rotation);

        // Text

        public EzPatch WithText(string text, Color? color = null)
        {
            Set(TextType, "text", ValueKind.Text, text ?? string.Empty);
            if (color.HasValue) WithTextColor(color.Value);
            return this;
        }

        public EzPatch WithTextColor(Color color) => SetColor(TextType, color);

        public EzPatch WithFontSize(int size) => Set(TextType, "fontSize", ValueKind.Int, number: Math.Max(1, size), scaled: true);

        public EzPatch WithFont(Font font) => Set(TextType, "font", ValueKind.Raw, Names.Of(font));

        public EzPatch WithAlign(TextAnchor alignment) => Set(TextType, "align", ValueKind.Raw, alignment.ToString());

        public EzPatch WithOverflow(VerticalWrapMode overflow) => Set(TextType, "verticalOverflow", ValueKind.Raw, overflow.ToString());

        // Image

        public EzPatch WithImageColor(Color color) => SetColor(ImageType, color);

        public EzPatch WithImagePng(string png) => Set(ImageType, "png", ValueKind.Text, png ?? string.Empty);

        public EzPatch WithSprite(string sprite) => Set(ImageType, "sprite", ValueKind.Text, sprite ?? string.Empty);

        public EzPatch WithMaterial(string material) => Set(ImageType, "material", ValueKind.Text, material ?? string.Empty);

        public EzPatch WithImageType(Image.Type type) => Set(ImageType, "imagetype", ValueKind.Raw, type.ToString());

        // Shows an item's icon, with a workshop skin when skinId is set.
        public EzPatch WithItem(int itemId, ulong skinId = 0UL)
        {
            Set(ImageType, "itemid", ValueKind.Int, number: itemId);
            return Set(ImageType, "skinid", ValueKind.ULong, number: unchecked((long)skinId));
        }

        // Raw image

        public EzPatch WithRawImageColor(Color color) => SetColor(RawImageType, color);

        public EzPatch WithRawImagePng(string png) => Set(RawImageType, "png", ValueKind.Text, png ?? string.Empty);

        public EzPatch WithRawImageSprite(string sprite) => Set(RawImageType, "sprite", ValueKind.Text, sprite ?? string.Empty);

        public EzPatch WithUrl(string url) => Set(RawImageType, "url", ValueKind.Text, url ?? string.Empty);

        // Shows a player's Steam avatar.
        public EzPatch WithSteamAvatar(ulong steamId) => Set(RawImageType, "steamid", ValueKind.Text, steamId.ToString());

        // Button

        public EzPatch WithButtonColor(Color color) => SetColor(ButtonType, color);

        // What the button runs when clicked. An empty command clicks to nothing.
        public EzPatch WithCommand(string command) => Set(ButtonType, "command", ValueKind.Text, command ?? string.Empty);

        // The element the button closes when clicked.
        public EzPatch WithClose(string name) => Set(ButtonType, "close", ValueKind.Text, name ?? string.Empty);

        public EzPatch WithButtonSprite(string sprite) => Set(ButtonType, "sprite", ValueKind.Text, sprite ?? string.Empty);

        // Outline

        public EzPatch WithOutline(Color color) => SetColor(OutlineType, color);

        public EzPatch WithOutline(Color color, float distance) => WithOutline(color, new Vector2(distance, -distance));

        public EzPatch WithOutline(Color color, Vector2 distance)
        {
            SetColor(OutlineType, color);
            Set(OutlineType, "distance", ValueKind.Vector, x: distance.x, y: distance.y);
            return this;
        }

        // Rect

        public EzPatch WithRect(Anchor anchor, Offset offset, float? rotation = null)
        {
            Set(RectType, "anchormin", ValueKind.Raw, anchor.MinString);
            Set(RectType, "anchormax", ValueKind.Raw, anchor.MaxString);
            Set(RectType, "offsetmin", ValueKind.Vector, x: offset.Min.x, y: offset.Min.y, scaled: true);
            Set(RectType, "offsetmax", ValueKind.Vector, x: offset.Max.x, y: offset.Max.y, scaled: true);
            if (rotation.HasValue) Set(RectType, "rotation", ValueKind.Float, x: rotation.Value);
            return this;
        }

        private EzPatch SetColor(string type, Color color)
            => color.IsDefault ? this : Set(type, "color", ValueKind.Color, color: color);

        private EzPatch Set(string type, string key, ValueKind kind, string text = null, long number = 0, float x = 0f, float y = 0f, Color color = default, bool scaled = false)
        {
            Part part = null;
            foreach (Part p in _parts)
                if (p.Type == type) { part = p; break; }
            if (part == null) _parts.Add(part = new Part { Type = type });
            Value value = new Value { Key = key, Kind = kind, Text = text, Number = number, X = x, Y = y, Color = color, Scaled = scaled };
            for (int i = 0; i < part.Values.Count; i++)
            {
                if (part.Values[i].Key != key) continue;
                part.Values[i] = value;
                return this;
            }
            part.Values.Add(value);
            return this;
        }

        // The JSON for these patches as one AddUI message. Safe to call from any thread.
        public static string ToJson(params EzPatch[] patches) => ToJson(1f, patches);

        // The same for a player at a UI size; only patches made with ScaleForPlayer use it.
        public static string ToJson(float scale, params EzPatch[] patches)
        {
            Json json = Json.Rent();
            json.Scale = scale > 0f ? scale : 1f;
            json.BeginArray();
            if (patches != null)
                foreach (EzPatch patch in patches)
                    patch?.Write(json);
            json.EndArray();
            return json.ToStringAndReturn();
        }

        public string ToJson() => ToJson(this);

        internal static bool AnyScalable(EzPatch[] patches)
        {
            foreach (EzPatch patch in patches)
                if (patch != null && patch.Scalable) return true;
            return false;
        }

        private void Write(Json json)
        {
            if (string.IsNullOrEmpty(Name)) return;
            json.BeginObject();
            json.Prop("name", Name);
            json.Prop("update", true);
            json.BeginArray("components");
            float scale = Scalable ? json.Scale : 1f;
            foreach (Part part in _parts)
            {
                json.BeginObject();
                json.PropRaw("type", part.Type);
                foreach (Value v in part.Values)
                {
                    float s = v.Scaled ? scale : 1f;
                    switch (v.Kind)
                    {
                        case ValueKind.Text: json.Prop(v.Key, v.Text); break;
                        case ValueKind.Raw: json.PropRaw(v.Key, v.Text); break;
                        case ValueKind.Int: json.Prop(v.Key, s == 1f ? (int)v.Number : Math.Max(1, (int)Math.Round(v.Number * s))); break;
                        case ValueKind.ULong: json.Prop(v.Key, unchecked((ulong)v.Number)); break;
                        case ValueKind.Float: json.Prop(v.Key, v.X); break;
                        case ValueKind.Color: json.PropColor(v.Key, v.Color); break;
                        case ValueKind.Vector: json.PropVector(v.Key, v.X * s, v.Y * s); break;
                    }
                }
                json.EndObject();
            }
            json.EndArray();
            json.EndObject();
        }
    }
}
