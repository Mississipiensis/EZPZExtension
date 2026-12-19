# Windows

## Containers

| Container | Draws | Notable setters |
|---|---|---|
| `BaseContainer` | Nothing; groups children | `WithFadeOut`, `NeedsCursor`, `NeedsKeyboard`, `DestroyExisting` |
| `ImageContainer` | An image: a color, a game sprite, a PNG from storage or an item icon | `WithColor`, `WithSprite`, `WithMaterial`, `WithImageType`, `WithPNG`, `WithIcon(itemId, skinId)`, `WithFadeIn` |
| `RawImageContainer` | A raw image: a texture, a game sprite, a stored PNG, a URL or a Steam avatar | `WithTexture`, `WithSprite`, `WithPNG`, `WithURL`, `WithSteamId`, `WithColor`, `WithMaterial` |
| `TextContainer` | Text | `WithText`, `WithSize`, `WithFont`, `WithColor`, `WithAlignment`, `WithWrapMode`, `SplitLines` |
| `ButtonContainer` | A clickable area | `WithCommand`, `WithCallback`, `CloseOnPress`, `WithColor`, `WithSprite` |
| `InputFieldContainer` | A text box players can type in | `WithText`, `WithCallback`, `WithCharacterLimit`, `WithLineType`, `AsPassword`, `AsReadOnly`, `Autofocus`, `InHudMenu` |

Every container is created in one of three ways:

```csharp
ImageContainer.Create("shop", Layer.Overall, anchor, offset);   // a new window on a layer
TextContainer.Create("shop.title", "shop", anchor, offset);    // a new root under an element drawn earlier
TextContainer.Create(window, anchor, offset);                 // a child of a container you are building
```

A container created under a parent name is its own root, so show it with its own `EzUI.Show`. Children get a generated name (16 hex characters) unless you call `WithName`. Give fixed names to anything you will patch or destroy later.

Shared settings on every container: `WithName`, `WithParent`, `WithAnchor`, `WithOffset`, `WithFadeOut`, `WithFade`, `DestroyExisting`, `NeedsCursor`, `NeedsKeyboard`, `WithOutline`, `WithCountdown`, `HideOnDeath`, `RedrawOnce`, `NoAutoRedraw`, `WithChildren`.

## Anchors and Offsets

An **anchor** says which points of the parent the element hangs from, as fractions (0 0 is the bottom left, 1 1 the top right). An **offset** moves the element's corners from those points, in 1280x720 units.

```csharp
Anchor.Center + new Offset(-100f, -50f, 100f, 50f)   // a 200x100 box in the middle
Anchor.FullStretch + new Offset(5f, 5f, -5f, -5f)    // fills the parent, 5 in from each side
Anchor.TopStretch + new Offset(0f, -30f, 0f, 0f)     // a 30 tall strip across the top
```

Ready made anchors: `TopLeft`, `TopCenter`, `TopRight`, `CenterLeft`, `Center`, `CenterRight`, `BottomLeft`, `BottomCenter`, `BottomRight`, `FullStretch`, `TopStretch`, `BottomStretch`, `LeftStretch`, `RightStretch`, `HorizontalCenterStretch`, `VerticalCenterStretch`. `new Offset(width, height)` is a box of that size centered on the anchor.

Keep offsets whole numbers where text is involved; half units can blur it.

## Layers

`Layer.Overall` (above everything), `Overlay`, `Hud`, `HudMenu`, `Under`, `Inventory`, `Crafting`, `Contacts`, `Clans`, `TechTree` and `Map`. HUD pieces belong on `Hud`; menus on `Overall` or `Overlay`.

## Colors

`new Color(r, g, b, a)` with 0 to 1 values, `new Color(255, 128, 0, 1f)`, or hex: `new Color("8BCB3A", 0.9f)` or simply `"8BCB3A"`. A color left unset is not written, so the client uses its own default.

## Styles and Prefabs

A `Style` bundles look settings so a window stays consistent. `EzStyle` has ready made ones: `Background`, `Panel`, `Header`, `Button`, `DisabledButton`, `Toggle`, `Close`, `Title`, dropdown styles, and the game's slot look `BeltSlot` and `BeltSlotText` (see [HUD](hud.md)). Apply one with `WithStyle`.

A `StylePreset` holds a full set, so a whole window can be re-themed: `window.WithStylePreset(myPreset)`.

`EzPrefab` builds common pieces in the window's style: `Background`, `Panel`, `Header`, `Title`, `Input`, `TextButton`, `CloseButton`, `Toggle`, `NextPage` and `PreviousPage`.

## Outlines and Countdowns

`WithOutline(new OutlineComponent(color, 1f))` draws a text or image outline (a shadow with a negative distance). `WithCountdown(new CountdownComponent(60))` makes the client count down in a text element on its own, with no messages from the server per second.

## Layouts and Paging

```csharp
GridLayoutGroup grid = new GridLayoutGroup(4, 3, Axis.Horizontal)
{
    Area = new Area(-300f, -200f, 300f, 200f),
    Spacing = new Spacing(5f, 5f),
};
window.WithLayoutGroup(grid, items, page, (index, item, parent, anchor, offset) =>
    TextContainer.Create(parent, anchor, offset).WithText(item.Name));

EzPrefab.NextPage(window, Anchor.BottomRight, new Offset(-40f, 5f, -5f, 25f), grid.HasNextPage(page, items.Count));
```

`VerticalLayoutGroup` and `HorizontalLayoutGroup` lay out one column or one row. Set `FixedSize` for cells of a fixed size; the group works out how many fit, and works it out again if the area changes.

## Scroll Lists

```csharp
ScrollContainer list = ScrollContainer.Create(window, Anchor.FullStretch, new Offset(10f, 10f, -10f, -50f))
    .Vertical(rows.Count * 32f);              // the content's full height
for (int i = 0; i < rows.Count; i++)
    TextContainer.Create(list, Anchor.TopStretch, new Offset(0f, -32f * (i + 1), -12f, -32f * i)).WithText(rows[i]);
```

- **Content:** children of a scroll container go into its content, which hangs from the top (or the left with `Horizontal(width)`).
- **Scrolling:** players scroll with the mouse wheel or the scrollbar.
- **Settings:** `WithMovement(Movement.Elastic)`, `WithInertia`, `WithSensitivity`, `StartAt(0)` to start at the bottom (or right end), and `WithScrollbar(new Scrollbar { ... })` or `WithScrollbar(null)` for none. The scrollbar's look, colors and size are fields on `Scrollbar`.

## Tooltips

`WithTooltip("Costs 50 scrap")` on any element shows the game's tooltip box while the mouse is over it.
