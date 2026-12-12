// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

namespace EZPZ.UI
{
    // Sprite paths that ship with the Rust client.
    public static class Sprites
    {
        public const string White = "assets/content/ui/ui.white.tga";
        public const string Background_Rounded = "assets/content/ui/ui.background.rounded.png";
        public const string Background_Rounded_top = "assets/content/ui/ui.background.rounded.top.png";
        public const string Background_Tile = "assets/content/ui/UI.Background.Tile.psd";
        public const string Background_Tile_Tex = "assets/content/ui/UI.Background.TileTex.psd";
        public const string Background_Transparent_Linear = "assets/content/ui/UI.Background.Transparent.Linear.psd";
        public const string Background_Transparent_LinearLTR = "assets/content/ui/UI.Background.Transparent.LinearLTR.tga";
        public const string Background_Transparent_Radial = "assets/content/ui/UI.Background.Transparent.Radial.psd";
        public const string Icon_Rust = "assets/content/ui/ui.icon.rust.png";
        // The tiled background of the game's toasts, written as the client lists it.
        public const string Background_Tile_Game = "assets/content/ui/ui.background.tile.psd";
        public const string Circle_White = "assets/icons/circle_closed_white.png";
        public const string Triangle_White = "assets/icons/triangle_white.png";
    }

    // Material paths that ship with the Rust client.
    public static class Materials
    {
        public const string BackgroundBlur = "assets/content/ui/uibackgroundblur.mat";
        public const string IngameMenuBlur = "assets/content/ui/uibackgroundblur-ingamemenu.mat";
        public const string MainMenuBlur = "assets/content/ui/uibackgroundblur-mainmenu.mat";
        public const string NoticeBlur = "assets/content/ui/uibackgroundblur-notice.mat";
        public const string GreyOut = "assets/icons/greyout.mat";
        public const string Icon = "assets/icons/iconmaterial.mat";
    }

    // A few of the game's icon sprites. Any path under assets/icons/ works with WithSprite.
    public static class Icon
    {
        public const string Add = "assets/icons/add.png";
        public const string Clear = "assets/icons/clear.png";
        public const string Close = "assets/icons/close.png";
        public const string Download = "assets/icons/download.png";
        public const string Gear = "assets/icons/gear.png";
        public const string Star = "assets/icons/star.png";
        public const string Weapon = "assets/icons/weapon.png";
        public const string Clan = "assets/icons/clan.png";
    }
}
