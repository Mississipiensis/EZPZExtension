// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;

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
    public sealed class EzPatch
    {
        private enum Kind { Text, Image, RawImage, Button, Rect }

        private readonly struct Change
        {
            public readonly Kind Kind;
            public readonly string Text;
            public readonly Color Color;
            public readonly Anchor Anchor;
            public readonly Offset Offset;
            public readonly float? Rotation;

            public Change(Kind kind, string text, Color color, Anchor anchor = default, Offset offset = default, float? rotation = null)
            {
                Kind = kind; Text = text; Color = color; Anchor = anchor; Offset = offset; Rotation = rotation;
            }
        }

        public string Name { get; }

        private readonly List<Change> _changes = new List<Change>(2);

        private EzPatch(string name) { Name = name; }

        // An empty patch for the named element; add changes with the With methods.
        public static EzPatch Element(string name) => new EzPatch(name);

        // Sets a text element's text, and its color when one is given.
        public static EzPatch Text(string name, string text, Color? color = null) => Element(name).WithText(text, color);

        public static EzPatch TextColor(string name, Color color) => Element(name).WithTextColor(color);

        public static EzPatch ImageColor(string name, Color color) => Element(name).WithImageColor(color);

        public static EzPatch RawImageColor(string name, Color color) => Element(name).WithRawImageColor(color);

        public static EzPatch ButtonColor(string name, Color color) => Element(name).WithButtonColor(color);

        // Swaps the stored image (an id from EzImages or ImageLibrary) a raw image or image shows.
        public static EzPatch RawImagePng(string name, string png) => Element(name).AddChange(new Change(Kind.RawImage, png ?? string.Empty, Color.DEFAULT));

        public static EzPatch ImagePng(string name, string png) => Element(name).AddChange(new Change(Kind.Image, png ?? string.Empty, Color.DEFAULT));

        private EzPatch AddChange(Change change)
        {
            _changes.Add(change);
            return this;
        }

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

        public EzPatch WithText(string text, Color? color = null)
        {
            _changes.Add(new Change(Kind.Text, text ?? string.Empty, color ?? Color.DEFAULT));
            return this;
        }

        public EzPatch WithTextColor(Color color)
        {
            _changes.Add(new Change(Kind.Text, null, color));
            return this;
        }

        public EzPatch WithImageColor(Color color)
        {
            _changes.Add(new Change(Kind.Image, null, color));
            return this;
        }

        public EzPatch WithRawImageColor(Color color)
        {
            _changes.Add(new Change(Kind.RawImage, null, color));
            return this;
        }

        public EzPatch WithButtonColor(Color color)
        {
            _changes.Add(new Change(Kind.Button, null, color));
            return this;
        }

        public EzPatch WithRect(Anchor anchor, Offset offset, float? rotation = null)
        {
            _changes.Add(new Change(Kind.Rect, null, Color.DEFAULT, anchor, offset, rotation));
            return this;
        }

        // The JSON for these patches as one AddUI message. Safe to call from any thread.
        public static string ToJson(params EzPatch[] patches)
        {
            Json json = Json.Rent();
            json.BeginArray();
            if (patches != null)
                foreach (EzPatch patch in patches)
                    patch?.Write(json);
            json.EndArray();
            return json.ToStringAndReturn();
        }

        public string ToJson() => ToJson(this);

        private void Write(Json json)
        {
            if (string.IsNullOrEmpty(Name)) return;
            json.BeginObject();
            json.Prop("name", Name);
            json.Prop("update", true);
            json.BeginArray("components");
            foreach (Change change in _changes)
            {
                json.BeginObject();
                switch (change.Kind)
                {
                    case Kind.Text:
                        json.PropRaw("type", "UnityEngine.UI.Text");
                        if (change.Text != null) json.Prop("text", change.Text);
                        break;
                    case Kind.Image:
                        json.PropRaw("type", "UnityEngine.UI.Image");
                        if (change.Text != null) json.Prop("png", change.Text);
                        break;
                    case Kind.RawImage:
                        json.PropRaw("type", "UnityEngine.UI.RawImage");
                        if (change.Text != null) json.Prop("png", change.Text);
                        break;
                    case Kind.Button:
                        json.PropRaw("type", "UnityEngine.UI.Button");
                        break;
                    case Kind.Rect:
                        json.PropRaw("type", "RectTransform");
                        json.PropRaw("anchormin", change.Anchor.MinString);
                        json.PropRaw("anchormax", change.Anchor.MaxString);
                        json.PropVector("offsetmin", change.Offset.Min.x, change.Offset.Min.y);
                        json.PropVector("offsetmax", change.Offset.Max.x, change.Offset.Max.y);
                        if (change.Rotation.HasValue) json.Prop("rotation", change.Rotation.Value);
                        break;
                }
                if (change.Kind != Kind.Rect && !change.Color.IsDefault) json.PropColor("color", change.Color);
                json.EndObject();
            }
            json.EndArray();
            json.EndObject();
        }
    }
}
