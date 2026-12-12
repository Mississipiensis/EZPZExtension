# Ready-Made Controls

## Confirm Dialogs

```csharp
EzDialog.Confirm(player, _callbacks, "Disband clan?", "This cannot be undone.", p => Disband(p));
EzDialog.Confirm(player, _callbacks, "Sell all?", $"You get {total} scrap.", p => Sell(p), p => Cancelled(p), "Sell", "Keep", yesColor: red);
```

- **The window:** a small window in the middle of the screen over a dimmed background, with a title, a message (line breaks allowed) and two buttons.
- **Answering:** either answer closes it with a quick fade, then runs your callback.
- **Protected buttons:** they have a short cooldown and the game's click sounds, so a double click can't answer twice.

## Click Cooldowns and Sounds

```csharp
ButtonContainer.Create(panel, anchor, offset)
    .WithCallback(_callbacks, arg => Buy(player, item), $"{player.UserIDString}.buy.{item.Id}", cooldown: 0.5f, sound: EzSound.Click);
```

- **Cooldown:** presses that come sooner than `cooldown` seconds after the last one, from the same player on the same button, are ignored. That holds even if the window was redrawn in between.
- **Sound:** plays a game sound to that player on each accepted press.
- **Playing sounds yourself:** `EzSound.Play(player, sound)` plays a sound at any time. Built in: `EzSound.Click`, `Confirm`, `Denied`, `Unlock` and `Notice`. Any effect prefab the game has works.

## Progress Bars

```csharp
EzBar.Create(hud, "hp", Anchor.FullStretch, Offset.zero, 0.8f, new Color("8BCB3A", 1f));   // value 0 to 1
EzUI.Show(player, hud);

EzBar.Set(player, "hp", 0.55f);                  // in place, one small update
EzBar.Set(player, "hp", 0.2f, red);              // and recolor
EzBar.Slide(player, "hp", 0.55f, 0.2f);          // eased over a quarter second
```

The bar is named as given and its fill is `<name>.fill`. Use `EzPatch` on either for anything else.

## Item Slots

```csharp
EzSlot.Create(panel, anchor, new Offset(0f, 0f, 60f, 60f), item.info.itemid, item.skin, item.amount, item.conditionNormalized);
```

The game's slot look:
- the faint square
- the item icon with its skin
- the amount in the bottom right, shown when above 1
- the green condition bar down the left, shown when a condition from 0 to 1 is given (pass -1 for none)
