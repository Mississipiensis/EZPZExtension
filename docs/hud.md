# HUD

## Placing Next to the Game's HUD

UI is laid out on a 1280x720 canvas that grows taller on 16:10 and 4:3 screens. An element placed with a fractional anchor (say 0.132 up the screen) drifts away from the belt on those screens, while the game's own HUD stays fixed to the screen's edges. To sit next to it on every screen, hang from the same edge point with fixed offsets:

```csharp
HudPlace bar = EzHud.Place(HudEdge.Hotbar, -100f, 90f, 200f, 12f);   // 200x12, 90 above the belt's edge
ImageContainer.Create("hp.bar", Layer.Hud, bar.Anchor, bar.Offset);
```

`Place(edge, x, y, width, height)` puts the box's bottom left corner `x, y` away from the edge point (right and up are positive).

| Edge | Point | The game's HUD there |
|---|---|---|
| `HudEdge.Hotbar` | Bottom center | The belt |
| `HudEdge.Compass` | Top center | The compass |
| `HudEdge.Vitals` | Bottom right | Health, food and water |
| `HudEdge.Chat` | Bottom left | Chat |
| `HudEdge.TopLeft`, `TopRight`, `Center` | | |

**Converting old configs:** if a plugin stores positions as screen fractions, `EzHud.FromFractions` converts them to the same spot hung from an edge. It looks identical on 16:9 and stays in place on other shapes:

```csharp
HudPlace place = EzHud.FromFractions(HudEdge.Hotbar, 0.4f, 0.132f, 0.6f, 0.15f);
```

## The Belt Slot Look

```csharp
ImageContainer slot = ImageContainer.Create(panel, anchor, offset).WithStyle(EzStyle.BeltSlot);
TextContainer.Create(slot, Anchor.FullStretch, new Offset(0f, 2f, -4f, 0f)).WithText("x3").WithStyle(EzStyle.BeltSlotText);
```

- **`EzStyle.BeltSlot`:** a faint square on the in-game menu blur, like the game's belt and inventory slots. The blur ignores a rounded sprite's corners, so slots are square.
- **`EzStyle.BeltSlotText`:** the game's slot text color at size 11, in the bottom right like an item count.
- **`EzStyle.BeltSlotGreen`:** the green of a slot's condition bar.
- **The tiled slot texture:** draw a raw image with `WithSprite("assets/content/ui/ui.background.tiletex.psd")`. An image (not raw image) with that sprite draws nothing.

## Hiding on Death

No UI should show on the death screen. Mark HUD windows once and EZPZ hides them when the player dies and brings them back when the player is alive and awake again:

```csharp
ImageContainer hud = ImageContainer.Create("hp", Layer.Hud, place.Anchor, place.Offset);
hud.HideOnDeath();                                  // comes back exactly as last shown
hud.HideOnDeath(p => DrawHealthBar(p));             // or redraw it fresh yourself
EzUI.Show(player, hud);
```

- **Showing while dead:** a marked window shown while the player is dead is kept for the respawn instead of sent.
- **Patches:** patches (`EzUI.Update`) are not replayed on restore. A window whose values change, such as a health bar, should pass a restore callback that draws it fresh.
- **Closing:** `EzUI.Destroy` or `DestroyAll` stops the window from coming back.
- **Timing:** EZPZ checks five times a second, so the window goes within 0.2 s of death.
