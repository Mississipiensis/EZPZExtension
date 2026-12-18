# Text

## Fonts and Sizes

`Font.RobotoCondensedBold` (the default), `RobotoCondensedRegular`, `DroidSansMono`, `PermanentMarker` and `PressStart2PRegular`. The default size is 14.

UI text renders about a quarter larger than the game's own HUD text at the same size, so match the game by eye: size 11 matches the item count on a belt slot, and size 12 matches the toast text.

## Line Breaks

The Ferrite client shows a line break inside one text label as the two characters `\n`. To show more than one line, draw one label per line:

```csharp
TextContainer.Create(panel, Anchor.FullStretch, Offset.zero)
    .WithText("Time left: 60s\nRemoved: 9")
    .WithAlignment(TextAnchor.UpperLeft)
    .SplitLines();
```

- **Breaks:** they can be real line breaks or the two characters `\n` from a lang or config file.
- **Stacking:** lines are stacked inside the element and placed by its alignment (upper, middle or lower, and left, center or right).
- **Names:** each line is a label named `<name>.line0`, `<name>.line1` and so on.
- **Line height:** it defaults to 1.25 times the font size; set your own with `SplitLines(lineHeight: 18f)`.
- **One line:** text with no break draws as a normal single label.

To patch the lines later, draw a fixed number with `SplitLines(lines: 3)`. Shorter text is padded with empty lines, and longer text joins onto the last line. Then:

```csharp
EzUI.Update(player, EzPatch.Lines("stats", newText, 3));
```

## Crisp Text on First Open

Text in a window opened by a chat command can look soft, because the chat box is closing as the window appears. `RedrawOnce` sends the window once more a moment later, which renders it crisp:

```csharp
window.RedrawOnce();       // 0.3 s later
window.RedrawOnce(0.5f);
```

The redraw is skipped if the window was shown again with `EzUI.Show` or closed with `EzUI.Destroy` in the meantime. `EzUI.Send`, `EzUI.Update` and a `CloseOnPress` button don't cancel it.

RedrawOnce also turns on DestroyExisting for the window, so the second send replaces the first instead of stacking a copy.

## Boxes That Are Too Short

The client hides (not shrinks) text whose box is shorter than about 1.15 times the font size. EZPZ checks every text element with a fixed pixel height and writes a warning to the console once per element:

```
[EZPZ] Text "Search" in shop.search is 14 tall at font size 14; the client hides text in a box shorter than about 16.1, so make it at least 17 tall.
```

Elements whose height comes from stretching anchors can't be checked this way.
