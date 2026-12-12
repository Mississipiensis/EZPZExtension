// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
#if FERRITE
using Ferrite;
using Ferrite.UI;
#else
using UnityEngine;
using UnityEngine.UI;
#endif

namespace EZPZ.UI
{
    public class ImageContainer : BaseContainer
    {
        internal Color Color = Color.DEFAULT;
        internal string Sprite, Material, Png;
        internal Image.Type ImageType = Image.Type.Simple;
        internal int ItemId;
        internal ulong SkinId;
        internal float FadeIn;

        public static new ImageContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            ImageContainer c = new ImageContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static new ImageContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            ImageContainer c = new ImageContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static new ImageContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            ImageContainer c = new ImageContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        public ImageContainer WithColor(Color color) { Color = color; return this; }
        public ImageContainer WithSprite(string sprite) { Sprite = sprite; return this; }
        public ImageContainer WithMaterial(string material) { Material = material; return this; }
        public ImageContainer WithImageType(Image.Type type) { ImageType = type; return this; }
        public ImageContainer WithPNG(string png) { Png = png; return this; }
        public ImageContainer WithFadeIn(float seconds) { FadeIn = seconds; return this; }

        // Shows an item's icon, optionally with a skin.
        public ImageContainer WithIcon(int itemId, ulong skinId = 0UL)
        {
            ItemId = itemId;
            SkinId = skinId;
            return this;
        }

        public ImageContainer WithStyle(Style style)
        {
            if (style == null) return this;
            Color = style.ImageColor;
            Sprite = style.Sprite;
            Material = style.Material;
            ImageType = style.ImageType;
            return this;
        }

        internal override void WriteGraphic(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.Image");
            if (!Color.IsDefault) json.PropColor("color", Color);
            if (!string.IsNullOrEmpty(Sprite)) json.Prop("sprite", Sprite);
            if (!string.IsNullOrEmpty(Material)) json.Prop("material", Material);
            if (ImageType != Image.Type.Simple) json.PropRaw("imagetype", ImageType.ToString());
            if (!string.IsNullOrEmpty(Png)) json.Prop("png", Png);
            if (ItemId != 0) json.Prop("itemid", ItemId);
            if (SkinId != 0UL) json.Prop("skinid", SkinId);
            WriteFadeIn(json, FadeIn);
            json.EndObject();
        }
    }

    public class RawImageContainer : BaseContainer
    {
        internal Color Color = Color.DEFAULT;
        internal string Texture = Sprites.Icon_Rust;
        internal string Sprite, Material, Png, Url, SteamId;
        internal float FadeIn;

        public static new RawImageContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            RawImageContainer c = new RawImageContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static new RawImageContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            RawImageContainer c = new RawImageContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static new RawImageContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            RawImageContainer c = new RawImageContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        public RawImageContainer WithColor(Color color) { Color = color; return this; }
        public RawImageContainer WithMaterial(string material) { Material = material; return this; }
        public RawImageContainer WithTexture(string texture) { Texture = texture; return this; }
        // A game sprite drawn as a raw image, such as the belt slot background
        // "assets/content/ui/ui.background.tiletex.psd". An Image with that sprite draws nothing.
        public RawImageContainer WithSprite(string sprite) { Sprite = sprite; return this; }
        // A CRC from FileStorage, as returned by image libraries.
        public RawImageContainer WithPNG(string png) { Png = png; return this; }
        public RawImageContainer WithURL(string url) { Url = url; return this; }
        public RawImageContainer WithSteamId(string steamId) { SteamId = steamId; return this; }
        public RawImageContainer WithFadeIn(float seconds) { FadeIn = seconds; return this; }

        public RawImageContainer WithStyle(Style style)
        {
            if (style == null) return this;
            Color = style.ImageColor;
            Material = style.Material;
            if (!string.IsNullOrEmpty(style.Texture)) Texture = style.Texture;
            return this;
        }

        internal override void WriteGraphic(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.RawImage");
            if (!Color.IsDefault) json.PropColor("color", Color);
            // The default texture is only a placeholder, so it is left out once a real image is set.
            bool hasImage = !string.IsNullOrEmpty(Sprite) || !string.IsNullOrEmpty(Png) || !string.IsNullOrEmpty(Url) || !string.IsNullOrEmpty(SteamId);
            if (!string.IsNullOrEmpty(Texture) && !(hasImage && Texture == Sprites.Icon_Rust)) json.Prop("texture", Texture);
            if (!string.IsNullOrEmpty(Sprite)) json.Prop("sprite", Sprite);
            if (!string.IsNullOrEmpty(Material)) json.Prop("material", Material);
            if (!string.IsNullOrEmpty(Png)) json.Prop("png", Png);
            if (!string.IsNullOrEmpty(Url)) json.Prop("url", Url);
            if (!string.IsNullOrEmpty(SteamId)) json.Prop("steamid", SteamId);
            WriteFadeIn(json, FadeIn);
            json.EndObject();
        }
    }

    // Shared by text and input fields.
    public abstract class TextBase : BaseContainer
    {
        internal string Text = string.Empty;
        internal Color Color = Color.DEFAULT;
        internal Font Font = Font.RobotoCondensedBold;
        internal int FontSize = 14;
        internal TextAnchor Alignment = TextAnchor.UpperLeft;
        internal float FadeIn;

        internal void WriteText(Json json)
        {
            json.Prop("text", Text ?? string.Empty);
            if (Font != Font.RobotoCondensedBold) json.PropRaw("font", Names.Of(Font));
            if (FontSize != 14) json.Prop("fontSize", FontSize);
            if (Alignment != TextAnchor.UpperLeft) json.PropRaw("align", Alignment.ToString());
            if (!Color.IsDefault) json.PropColor("color", Color);
        }
    }

    public class TextContainer : TextBase
    {
        internal VerticalWrapMode WrapMode = VerticalWrapMode.Truncate;

        public static new TextContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            TextContainer c = new TextContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static new TextContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            TextContainer c = new TextContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static new TextContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            TextContainer c = new TextContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        public TextContainer WithText(string text) { Text = text; return this; }
        public TextContainer WithColor(Color color) { Color = color; return this; }
        public TextContainer WithFont(Font font) { Font = font; return this; }
        public TextContainer WithSize(int size) { FontSize = size; return this; }
        public TextContainer WithAlignment(TextAnchor alignment) { Alignment = alignment; return this; }
        public TextContainer WithWrapMode(VerticalWrapMode mode) { WrapMode = mode; return this; }
        public TextContainer WithFadeIn(float seconds) { FadeIn = seconds; return this; }

        public TextContainer WithStyle(Style style)
        {
            if (style == null) return this;
            Color = style.FontColor;
            Font = style.Font;
            FontSize = style.FontSize;
            Alignment = style.Alignment;
            WrapMode = style.WrapMode;
            return this;
        }

        internal override void WriteGraphic(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.Text");
            WriteText(json);
            if (WrapMode != VerticalWrapMode.Truncate) json.PropRaw("verticalOverflow", WrapMode.ToString());
            WriteFadeIn(json, FadeIn);
            json.EndObject();
        }
    }

    public class ButtonContainer : BaseContainer
    {
        internal Color Color = Color.DEFAULT;
        internal string Sprite, Material, Command, Close;
        internal Image.Type ImageType = Image.Type.Simple;
        internal float FadeIn;

        public static new ButtonContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            ButtonContainer c = new ButtonContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static new ButtonContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            ButtonContainer c = new ButtonContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static new ButtonContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            ButtonContainer c = new ButtonContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        public ButtonContainer WithColor(Color color) { Color = color; return this; }
        public ButtonContainer WithSprite(string sprite) { Sprite = sprite; return this; }
        public ButtonContainer WithMaterial(string material) { Material = material; return this; }
        public ButtonContainer WithImageType(Image.Type type) { ImageType = type; return this; }
        public ButtonContainer WithFadeIn(float seconds) { FadeIn = seconds; return this; }

        // Runs a console command as the clicking player.
        public ButtonContainer WithCommand(string command) { Command = command; return this; }

        // Closes the named element (this button's root when no name is given) when pressed.
        public ButtonContainer CloseOnPress(string name = null) { Close = name ?? Root.Name; return this; }

        // Calls back into the plugin when pressed. The name identifies the callback, so give each
        // button a name that is unique for the player, such as "{userid}.close".
        public ButtonContainer WithCallback(CommandCallbackHandler handler, Action<ConsoleSystem.Arg> callback, string name = null)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler), "WithCallback needs a CommandCallbackHandler. Create one with new CommandCallbackHandler(this) in your plugin.");
            name = string.IsNullOrEmpty(name) ? NewName() : CommandCallbackHandler.Clean(name);
            Command = handler.CommandFor(name);
            AddCallback(handler, name, callback);
            return this;
        }

        public ButtonContainer WithStyle(Style style)
        {
            if (style == null) return this;
            Color = style.ImageColor;
            Sprite = style.Sprite;
            Material = style.Material;
            ImageType = style.ImageType;
            return this;
        }

        internal override void WriteGraphic(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.Button");
            if (!Color.IsDefault) json.PropColor("color", Color);
            if (!string.IsNullOrEmpty(Sprite)) json.Prop("sprite", Sprite);
            if (!string.IsNullOrEmpty(Material)) json.Prop("material", Material);
            if (ImageType != Image.Type.Simple) json.PropRaw("imagetype", ImageType.ToString());
            if (!string.IsNullOrEmpty(Command)) json.Prop("command", Command);
            if (!string.IsNullOrEmpty(Close)) json.Prop("close", Close);
            WriteFadeIn(json, FadeIn);
            json.EndObject();
        }
    }

    public class InputFieldContainer : TextBase
    {
        internal string Command;
        internal int CharacterLimit;
        internal InputField.LineType LineType = InputField.LineType.SingleLine;
        internal bool ReadOnly, Password, NeedsKeyboardFlag, HudMenu, AutoFocus;

        public static new InputFieldContainer Create(string name, Layer layer, Anchor anchor, Offset offset)
        {
            InputFieldContainer c = new InputFieldContainer();
            c.InitRoot(name, Names.Of(layer), anchor, offset);
            return c;
        }

        public static new InputFieldContainer Create(string name, string parent, Anchor anchor, Offset offset)
        {
            InputFieldContainer c = new InputFieldContainer();
            c.InitRoot(name, parent, anchor, offset);
            return c;
        }

        public static new InputFieldContainer Create(BaseContainer parent, Anchor anchor, Offset offset)
        {
            InputFieldContainer c = new InputFieldContainer();
            c.InitChild(parent, anchor, offset);
            return c;
        }

        public InputFieldContainer WithText(string text) { Text = text; return this; }
        public InputFieldContainer WithColor(Color color) { Color = color; return this; }
        public InputFieldContainer WithFont(Font font) { Font = font; return this; }
        public InputFieldContainer WithSize(int size) { FontSize = size; return this; }
        public InputFieldContainer WithAlignment(TextAnchor alignment) { Alignment = alignment; return this; }
        public InputFieldContainer WithLineType(InputField.LineType type) { LineType = type; return this; }
        public InputFieldContainer WithCharacterLimit(int limit) { CharacterLimit = limit; return this; }
        public InputFieldContainer WithFadeIn(float seconds) { FadeIn = seconds; return this; }
        public InputFieldContainer WithCommand(string command) { Command = command; return this; }
        public new InputFieldContainer NeedsKeyboard() { NeedsKeyboardFlag = true; return this; }
        // Lets the field take typing while the inventory or other HUD menus are open.
        public InputFieldContainer InHudMenu() { HudMenu = true; return this; }
        public InputFieldContainer Autofocus() { AutoFocus = true; return this; }
        public InputFieldContainer AsPassword() { Password = true; return this; }
        public InputFieldContainer AsReadOnly() { ReadOnly = true; return this; }

        // Calls back with the typed text in arg.Args[1] onwards.
        public InputFieldContainer WithCallback(CommandCallbackHandler handler, Action<ConsoleSystem.Arg> callback, string name = null)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler), "WithCallback needs a CommandCallbackHandler. Create one with new CommandCallbackHandler(this) in your plugin.");
            name = string.IsNullOrEmpty(name) ? NewName() : CommandCallbackHandler.Clean(name);
            Command = handler.CommandFor(name);
            AddCallback(handler, name, callback);
            return this;
        }

        public InputFieldContainer WithStyle(Style style)
        {
            if (style == null) return this;
            Color = style.FontColor;
            Font = style.Font;
            FontSize = style.FontSize;
            Alignment = style.Alignment;
            LineType = style.LineType;
            return this;
        }

        internal override void WriteGraphic(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.InputField");
            WriteText(json);
            if (!string.IsNullOrEmpty(Command)) json.Prop("command", Command);
            if (CharacterLimit > 0) json.Prop("characterLimit", CharacterLimit);
            if (LineType != InputField.LineType.SingleLine) json.PropRaw("lineType", LineType.ToString());
            if (ReadOnly) json.Prop("readOnly", true);
            if (Password) json.Prop("password", true);
            if (NeedsKeyboardFlag) json.Prop("needsKeyboard", true);
            if (HudMenu) json.Prop("hudMenuInput", true);
            if (AutoFocus) json.Prop("autofocus", true);
            WriteFadeIn(json, FadeIn);
            json.EndObject();
        }
    }
}
