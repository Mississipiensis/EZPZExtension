# Fades and Toasts

## Fades

The client can fade elements in when they appear and out when they are destroyed. `WithFade` sets that for a whole window:

```csharp
ImageContainer hud = ImageContainer.Create("save.bar", Layer.Hud, place.Anchor, place.Offset);
hud.WithFade(EzFade.Soft);
// ... children ...
EzUI.Show(player, hud);

// later
EzUI.DestroyAll(player, hud);
```

| Fade | In | Out | Text out |
|---|---|---|---|
| `EzFade.Soft` | 0.35 s | 0.5 s | 0.35 s |
| `EzFade.Quick` | 0.15 s | 0.2 s | 0.15 s |
| `new EzFade(in, out, textOut)` | yours | yours | yours (0 uses out) |

Notes:

- **Text fades out faster:** solid text fading as long as faint panels seems to linger after them, so a shorter text fade makes every part vanish together.
- **Close with `DestroyAll`:** the client fades only the element named in a destroy, and destroying a parent drops its children at once. `EzUI.DestroyAll(player, window)` destroys every part by name, children first, in one go, so each part plays its own fade. Keep the container object (or use fixed names), since generated child names are only known to it.
- **Per-element fades still win:** an element's own `WithFadeIn` and `WithFadeOut` override the window's fade.
- **Patches never fade:** in-place updates don't replay a fade-in.

## Toasts

Toasts are the short banners the game shows above the belt, like "You can't build here".

**The game's own toast**, with its own look, sound and timing:

```csharp
EzToast.Native(player, "Saved");                       // blue
EzToast.Native(player, "Not enough scrap", NativeToast.Red);
```

Styles: `Blue`, `Red`, `BlueLong`, `BlueShort`, `ServerEvent` and `Error`.

**The game's toast drawn as UI**, which can take any colors:

```csharp
EzToast.Show(player, "Saved", NativeToast.Blue);                    // the game's colors and times
EzToast.Show(player, "Clan invite sent",
    new Color("8BCB3A", 0.902f),     // background
    new Color("E8F5D5", 1f));        // text and icon
EzToast.Show(player, "Raid alert", bg, fg, seconds: 5f, icon: EzToast.WarningIcon);
```

`EzToast.Show` uses the game's own values, read from the client:

- **Position:** hung from the bottom center, its middle 138 up from the bottom.
- **Background:** the game's tiled toast background, 41.6 tall.
- **Layout:** 15 padding, a 29 wide icon box, and the text's 15 and 59 margins.
- **Text:** Roboto Condensed Bold in capitals.
- **Width:** worked out from the font's own letter widths, from 150 up to 850.
- **Colors and times:** the per-style colors, the times on screen (3 s; 6 s for `BlueLong`, 1 s for `BlueShort`, 5 s for `Error`) and the fade out (1 s; 0.1 s for `Error`).

A new toast replaces the one showing.

**Icons:** the game draws its toast icons from a licensed icon font that UI can't use. EZPZ builds them from the game's own white circle and triangle sprites, with the "i" or "!" in the background color so it reads as cut out. They're close but not pixel-identical. Pass `icon: ""` for none, or any sprite path for your own.
