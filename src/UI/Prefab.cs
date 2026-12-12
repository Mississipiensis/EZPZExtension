// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

#if FERRITE
using Ferrite;
using Ferrite.UI;
#else
using UnityEngine;
using UnityEngine.UI;
#endif

namespace EZPZ.UI
{
    // The built in look: dark rounded panels with a green accent. Copy a style with new Style(EzStyle.X)
    // and change what you need rather than editing these.
    public static class EzStyle
    {
        private static Style Rounded(Color color, string material = null) => new Style
        {
            ImageColor = color,
            Sprite = Sprites.Background_Rounded,
            Material = material,
            ImageType = Image.Type.Tiled,
            FontSize = 14,
            Alignment = TextAnchor.MiddleCenter
        };

        public static readonly Style Background = Rounded(new Color("151515", 0.94f), Materials.BackgroundBlur);
        public static readonly Style Panel = Rounded(new Color("FFFFFF", 0.165f));
        public static readonly Style Header = Rounded(new Color("2A2E31", 1f));
        public static readonly Style Button = Rounded(new Color("2A2E31", 1f));
        public static readonly Style DisabledButton = Rounded(new Color("2A2E31", 0.8f));
        public static readonly Style Toggle = Rounded(new Color("9CB887", 1f));
        public static readonly Style Close = Close16();
        public static readonly Style DropdownButton = Rounded(new Color("2A2E31", 1f));
        public static readonly Style DropdownBody = Rounded(new Color("151515", 0.98f));
        public static readonly Style DropdownItem = Rounded(new Color("FFFFFF", 0.1f));
        public static readonly Style Title = new Style { FontSize = 18, Font = Font.PermanentMarker, Alignment = TextAnchor.MiddleLeft, WrapMode = VerticalWrapMode.Overflow };

        // The game's own belt and inventory slot look: a faint square on the in-game menu blur. The blur
        // material ignores a rounded sprite's corners, so slots are square.
        public static readonly Style BeltSlot = new Style { ImageColor = new Color(1f, 1f, 1f, 0.03f), Material = Materials.IngameMenuBlur };

        // Text on a slot, like the native item count: size 11 matches the game's own count on screen.
        public static readonly Style BeltSlotText = new Style { Font = Font.RobotoCondensedBold, FontColor = new Color(0.894f, 0.855f, 0.82f, 1f), FontSize = 11, Alignment = TextAnchor.LowerRight };

        // The green of a slot's condition bar.
        public static readonly Color BeltSlotGreen = new Color("718B43", 1f);

        private static Style Close16()
        {
            Style s = Rounded(new Color("CE422B", 1f));
            s.FontSize = 16;
            s.WrapMode = VerticalWrapMode.Overflow;
            return s;
        }

        public static readonly OutlineComponent GreenOutline = new OutlineComponent(new Color("9CB887", 1f));
        public static readonly OutlineComponent BlueOutline = new OutlineComponent(new Color("3D85C6", 1f));
        public static readonly OutlineComponent RedOutline = new OutlineComponent(new Color("CE422B", 1f));
        public static readonly OutlineComponent BlackOutline = new OutlineComponent(new Color(0.09f, 0.09f, 0.08f, 0.9f));
    }

    // Ready made pieces built from a StylePreset. Each one takes the preset it is given, or the
    // preset of the window it is placed in (set by Prefab.Background), or the built in EzStyle.
    public static class EzPrefab
    {
        private static StylePreset PresetOf(BaseContainer parent, StylePreset preset) => preset ?? parent?.Root?.Preset ?? Default;

        private static readonly StylePreset Default = new StylePreset();

        public static ImageContainer Background(string name, Layer layer, Anchor anchor, Offset offset, StylePreset preset = null)
        {
            ImageContainer root = ImageContainer.Create(name, layer, anchor, offset);
            root.Preset = preset ?? Default;
            return root.WithStyle(root.Preset.Background);
        }

        public static ImageContainer Panel(BaseContainer parent, Anchor anchor, Offset offset, StylePreset preset = null)
            => ImageContainer.Create(parent, anchor, offset).WithStyle(PresetOf(parent, preset).Panel);

        public static ImageContainer Header(BaseContainer parent, Anchor anchor, Offset offset, StylePreset preset = null)
            => ImageContainer.Create(parent, anchor, offset).WithStyle(PresetOf(parent, preset).Header);

        public static TextContainer Title(BaseContainer parent, Anchor anchor, Offset offset, string text, StylePreset preset = null)
            => TextContainer.Create(parent, anchor, offset).WithStyle(PresetOf(parent, preset).Header).WithText(text);

        // A rounded box with a text field inside it. Chain WithCallback on the result to read what was typed.
        public static InputFieldContainer Input(BaseContainer parent, Anchor anchor, Offset offset, string text, StylePreset preset = null)
        {
            StylePreset p = PresetOf(parent, preset);
            InputFieldContainer field = null;
            ImageContainer.Create(parent, anchor, offset)
                .WithStyle(p.Button)
                .WithChildren(box =>
                {
                    field = InputFieldContainer.Create(box, Anchor.FullStretch, new Offset(5f, 0f, -5f, 0f))
                        .WithStyle(p.Button)
                        .WithAlignment(TextAnchor.MiddleLeft)
                        .WithText(text);
                });
            return field;
        }

        public static ButtonContainer TextButton(BaseContainer parent, Anchor anchor, Offset offset, string text, Style style = null, OutlineComponent outline = null, StylePreset preset = null)
        {
            StylePreset p = PresetOf(parent, preset);
            Style s = style ?? p.Button;
            ButtonContainer button = null;
            BaseContainer box = ImageContainer.Create(parent, anchor, offset).WithStyle(s);
            if (outline != null) box.WithOutline(outline);
            box.WithChildren(b =>
            {
                TextContainer.Create(b, Anchor.FullStretch, Offset.zero).WithStyle(s).WithText(text);
                button = ButtonContainer.Create(b, Anchor.FullStretch, Offset.zero).WithColor(Color.Clear);
            });
            return button;
        }

        public static ButtonContainer CloseButton(BaseContainer parent, Anchor anchor, Offset offset, OutlineComponent outline = null, StylePreset preset = null)
        {
            StylePreset p = PresetOf(parent, preset);
            ButtonContainer button = null;
            BaseContainer box = ImageContainer.Create(parent, anchor, offset).WithStyle(p.Button);
            if (outline != null) box.WithOutline(outline);
            box.WithChildren(b =>
            {
                TextContainer.Create(b, Anchor.FullStretch, Offset.zero).WithStyle(p.Close).WithText("✘");
                button = ButtonContainer.Create(b, Anchor.FullStretch, Offset.zero).WithColor(Color.Clear);
            });
            return button;
        }

        // A small square that is filled when on.
        public static ButtonContainer Toggle(BaseContainer parent, Anchor anchor, Offset offset, bool isOn, StylePreset preset = null)
        {
            StylePreset p = PresetOf(parent, preset);
            ButtonContainer button = null;
            ImageContainer.Create(parent, anchor, offset)
                .WithStyle(p.Button)
                .WithChildren(b =>
                {
                    if (isOn)
                        ImageContainer.Create(b, Anchor.FullStretch, new Offset(2.5f, 2.5f, -2.5f, -2.5f)).WithStyle(p.Toggle);
                    button = ButtonContainer.Create(b, Anchor.FullStretch, Offset.zero).WithColor(Color.Clear);
                });
            return button;
        }

        public static ButtonContainer NextPage(BaseContainer parent, Anchor anchor, Offset offset, bool enabled, StylePreset preset = null)
            => TextButton(parent, anchor, offset, ">", enabled ? PresetOf(parent, preset).Button : PresetOf(parent, preset).DisabledButton, null, preset);

        public static ButtonContainer PreviousPage(BaseContainer parent, Anchor anchor, Offset offset, bool enabled, StylePreset preset = null)
            => TextButton(parent, anchor, offset, "<", enabled ? PresetOf(parent, preset).Button : PresetOf(parent, preset).DisabledButton, null, preset);
    }
}
