# Inputs and the Game's Own UI

## Inputs

Each control keeps its value per player and changes in place when used, so the window never redraws. `EzInputs.ValueOf(player, name)` reads the last value.

```csharp
EzInputs.SearchBox(panel, anchor, offset, _callbacks, $"{player.UserIDString}.search", (p, text) => Filter(p, text));
EzInputs.Stepper(panel, anchor, offset, _callbacks, player, "amount", 1, 1, 100, 1, (p, v) => SetAmount(p, (int)v));
EzInputs.Slider(panel, anchor, offset, _callbacks, player, "volume", 50, 0, 100, 10, green, (p, v) => SetVolume(p, v));
EzInputs.Dropdown(panel, anchor, offset, _callbacks, player, "sort", new[] { "Name", "Price", "Newest" }, 0, (p, i) => Sort(p, i));
```

- **Search box:** a text box. It calls back with the trimmed text when the player presses Enter or clicks away.
- **Stepper:** `[-] value [+]` between a minimum and a maximum. The label is `<name>.value`, written with the number format you give (`"0"` by default).
- **Slider:** a bar the player clicks along. It snaps to the number of steps (2 to 50). It is an `EzBar`, so `EzBar.Set` moves it too.
- **Dropdown:** a button showing the chosen option. It opens a list of all options under itself, in the same parent. Put it near the end of its parent, so the list draws over the parent's other pieces. The label is `<name>.label` and the list is `<name>.list`.

## Countdown Bars

```csharp
EzCountdown.Create(hud, "raid", Anchor.FullStretch, Offset.zero, 300, red);   // text "%TIME_LEFT%" in mm:ss
EzUI.Show(player, hud);
EzCountdown.Start(player, "raid", 300, p => RaidOver(p));
```

- **Time text:** the client counts it by itself, so it ticks smoothly at no cost to the server.
- **The bar:** the server moves it in place, at most twice a second and no more than 200 times in all.
- **When it ends:** `onDone` runs at zero, unless the bar was closed with `EzUI.Destroy` first. It also stops when your plugin unloads; pass the plugin first, as in `EzCountdown.Start(this, player, "raid", 300)`, when `onDone` is not one of its own methods or lambdas.

## Toast Queue

`EzToast.Queue(player, text, style)` works like `EzToast.Show`, except that it waits for the toast already showing to finish and fade instead of replacing it. Up to 8 can wait per player.

## Themes

```csharp
EzTheme.Choose(player, "light");                                   // "default", "light" and "contrast" come built in
EzPrefab.Background("shop", Layer.Overall, anchor, offset, EzTheme.For(player));
EzTheme.Register("ocean", myPreset);                               // add your own StylePreset
```

Every `EzPrefab` piece in the window follows the preset given to its background. The player's choice lasts until the server restarts. Save `EzTheme.NameFor(player)` in your plugin's data to keep it longer.

## UI Size Per Player

```csharp
EzScale.Set(player, 1.25f);         // 0.5 to 2, in steps of 0.05
root.ScaleForPlayer();              // this window follows it
```

- **What scales:** offsets and font sizes. Anchors don't, since they are already fractions of the screen.
- **Several players:** `EzUI.Show(players, window)` builds the window once per size in use.
- **Patches:** patches are sent as given unless you add `.ScaleForPlayer()` to them, which scales their offsets and font sizes the same way. `EzTabs` does it on its own for a scaled window.

## Phrases in Windows

`TextContainer.WithPhrase(plugin, key, player, args)` writes one of an `EzPlugin`'s phrases in the player's language, filled with the arguments.

## The Game's Vitals

The column of status entries above the health bar, where "Building Privilege" shows, can hold your entries. The game draws them, so they match its own on every screen.

```csharp
EzVitals.Set(player, "raidblock", new EzVital
{
    Left = "RAID BLOCKED",
    Right = "{timeleft:mm\\:ss}",
    TimeLeft = 300,
    Background = new Color("CE422B", 0.8f),
    Icon = iconId,                      // from EzImages.Store or EzImages.Load
});
EzVitals.Remove(player, "raidblock");
```

- **Shared list:** every plugin's entries go in the player's one list, each under its own key, up to 16.
- **How updates are sent:** the whole list goes out on every change, because the game replaces it each time.
- **Icons:** must be server images. The game's vitals can't show sprite paths.
- **TimeLeft:** counts down on the client inside `Right`, through a `{timeleft:...}` token. Nothing happens when it reaches zero.

## Pie Menus

The game's round menu, the one used for doors and tools, filled with your choices:

```csharp
EzPie.Open(player, _callbacks, new[]
{
    new EzPieItem { Name = "Home", Description = "Teleport home", Sprite = "assets/icons/home.png", OnPick = p => Home(p) },
    new EzPieItem { Name = "Close", Sprite = "assets/icons/close.png" },
});
```

- **Choices:** each takes a sprite or a server image id (`ImageId`), and can be disabled or selected.
- **Callbacks:** `OnPick` runs when it's chosen. `OnNext` and `OnPrevious` add arrows to page through options.
- **Unhandled choices:** a choice with no `OnPick` just closes the menu.
- **No CanUseUI:** vitals and pie menus are sent through the game's own messages, not as UI, so `CanUseUI` doesn't see them.

## Drag and Drop

```csharp
ImageContainer.Create(panel, anchor, offset).WithIcon(itemId)
    .WithDraggable(new EzDraggable { Filter = "ammo", LimitToParent = true }).WithName("kit.item.3");
ImageContainer.Create(panel, anchor, offset).WithSlot("ammo").WithName("kit.slot.3");

_callbacks.OnDrop("kit.", (player, drop) => Move(player, drop.Dragged, drop.DraggedSlot, drop.Swapped, drop.SwappedSlot));
_callbacks.OnDrag("hud.", (player, name, position, kind) => Remember(player, name, position, kind));
```

- **Draggable:** `WithDraggable` writes the game's Draggable component. Unset fields keep the game's defaults. The window needs the cursor.
- **Slot:** `WithSlot` marks a place draggables can drop on. A slot with a filter only takes draggables with the same filter.
- **OnDrop:** runs when a draggable whose name, or the name of the one it swapped with, starts with your prefix is dropped.
- **OnDrag:** runs for each reported move of a draggable that has a `PositionRPC`. The position comes in the form that `PositionRPC` names.
- **Clean up:** listeners go away when the plugin unloads.
- **Carbon:** the reports come in through the extension's own plugin, which Carbon doesn't load. On Carbon, `OnDrop` and `OnDrag` stay silent.
