# Updating in Place

When something on an open window changes, such as a balance, a tab's highlight or a progress bar, send a patch instead of showing the window again. A patch changes only the given values on elements that are already on screen. A full redraw makes the window flash and resends everything.

```csharp
EzUI.Update(player,
    EzPatch.Text("shop.balance", "$120", Color.White),
    EzPatch.ImageColor("shop.tab.2", activeColor),
    EzPatch.ImageColor("shop.tab.1", idleColor),
    EzPatch.Rect("shop.bar", new Anchor(0f, 0f, 0.4f, 1f), Offset.zero));
```

All patches go to the player in one message.

## Patches

| Patch | Changes |
|---|---|
| `EzPatch.Text(name, text, color?)` | A text element's text, and its color when given |
| `EzPatch.TextColor(name, color)` | A text element's color |
| `EzPatch.ImageColor(name, color)` | An image's color |
| `EzPatch.RawImageColor(name, color)` | A raw image's color |
| `EzPatch.ButtonColor(name, color)` | A button's color |
| `EzPatch.Rect(name, anchor, offset)` | An element's position and size; all four values are sent |
| `EzPatch.Lines(name, text, lines, color?)` | The labels of a text drawn with `SplitLines(lines)` |

Several changes to one element: `EzPatch.Element("x").WithText("5").WithRect(anchor, offset)`.

## Many Players

```csharp
string json = EzPatch.ToJson(EzPatch.Text("event.timer", "2:00"));   // build once
EzUI.Send(BasePlayer.activePlayerList, json);
// or simply
EzUI.Update(BasePlayer.activePlayerList, EzPatch.Text("event.timer", "2:00"));
```

## Rules for Patching

- **Fixed names:** give every element you will patch a fixed name with `WithName`, or create it with a name.
- **Same element type:** a text patch only changes text elements, an image patch only images, and so on.
- **No fades:** patches never replay a fade-in.
- **Switching views:** draw every view when the window opens, each in its own named holder, park the hidden ones off screen (an offset x of 5000), and on a click patch the holders' rects and the buttons' colors. Nothing is redrawn.
- **Click areas:** a fully clear image still catches clicks. Draw full-size holders before the buttons they overlap, or the buttons stop responding.

## Tabs That Never Redraw

`EzTabs` builds that pattern for you:

```csharp
EzTabs tabs = EzTabs.Create("shop", window, _callbacks, Anchor.FullStretch, new Offset(10f, 10f, -10f, -50f))
    .Tab("weapons", "Weapons", Anchor.TopLeft, new Offset(10f, -40f, 110f, -10f), view => DrawWeapons(view))
    .Tab("armor", "Armor", Anchor.TopLeft, new Offset(115f, -40f, 215f, -10f), view => DrawArmor(view));
tabs.Build(player, "weapons");     // adds every view (first) and the tab buttons (last) to the window
EzUI.Show(player, window);
```

- **Switching:** a click on a tab sends one update that moves the old view off screen, brings the new one in and recolors both buttons.
- **Doing it yourself:** `tabs.Switch(player, "armor")` switches from code, and `EzTabs.OpenTab(player, "shop")` says which tab is open.
- **Colors:** set `ActiveColor`, `IdleColor` and `ButtonText`.
- **After a switch:** `OnSwitch` runs every time the tab changes.
