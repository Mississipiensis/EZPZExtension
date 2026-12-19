# Troubleshooting

## A Window Doesn't Show

- **Blocked:** `EzUI.Show` returned false because another plugin blocked UI for that player through `CanUseUI`, or the player has no connection.
- **Missing parent:** the window's parent doesn't exist on the client. A root needs a layer or the name of an element that is already on screen.
- **Hidden on death:** it's a `HideOnDeath` window and the player is dead, so it will show after respawn.

## Text Is Missing

- **Box too short:** look for an `[EZPZ] Text ... tall at font size ...` warning. The box is shorter than about 1.15 times the font size, so the client hides the text.
- **Line breaks:** the text has a line break and shows `\n`. Use `SplitLines()` ([Text](text.md)).

## Text Is Blurry

- **Soft on first open:** EZPZ redraws text once after a window is first shown with `EzUI.Show` ([Text](text.md)). A window sent with `EzUI.Send` doesn't get this; show it with `EzUI.Show`, or use `RedrawOnce()`.
- **Half units:** use whole-number offsets, and keep text boxes an even height.

## Buttons Don't Respond

- **Covered:** a fully clear image drawn after the button covers it. Draw full-size holders first and buttons last.
- **Callbacks gone:** the window was replaced or destroyed, which drops its callbacks. Show it again to register them.

## A White Square Instead of an Icon

The sprite path doesn't exist in the client. Use paths the game ships (`Sprites`, `Materials` and `Icon` list some), and check the spelling.

## The Window Flashes on a Click

It's being shown again on every click. Patch it with `EzUI.Update` instead ([Updating in Place](updating-in-place.md)).

## UI Sits in the Wrong Place on Some Screens

It's anchored with fractions. Hang it from a screen edge with `EzHud` ([HUD](hud.md)).

## Console Messages From EZPZ

| Message | Meaning |
|---|---|
| `EZPZExtension <version> by Mississipiensis loaded` | Running |
| `Config file ... could not be read, so the defaults are used` | A typo in a config; the bad file is kept as `.json.bad` |
| `The phrase "..." doesn't match its N argument(s)` | A lang placeholder like `{1}` has no value |
| `UI callback '...' failed` | The plugin's callback threw; the stack trace follows |
| `This host has no timer library EZPZ can use` | `HideOnDeath`, `RedrawOnce`, the automatic text redraw and self-closing toasts are off on this host |
| `This host's ... library has no ... that fits` | A host whose lang or permission library has a shape EZPZ doesn't know |

## Seeing What a Player Has

`ezpz.ui <player name or Steam ID>` in the server console (or as an admin) lists the following. It works on Oxide servers; Carbon loads extensions differently, so the command isn't there.
- the last 20 EZPZ windows sent to that player, with their sizes
- which windows hold click callbacks, per plugin
- how many animations are running
- whether the HUD is hidden for the death screen

Two more forms look at the whole server:
- `ezpz.ui usage` lists the windows that sent the most since the server started: how often each was shown, updated and closed, and how many KB it sent. Windows with generated names are counted together as `(unnamed)`. `ezpz.ui usage <part of a name>` shows only matching windows, and `ezpz.ui usage reset` starts the count again.
- `ezpz.ui layout` lists windows hung straight off a layer that run off the screen on 4:3, 16:10 or 16:9 screens, and by how much. Each window is checked once, the first time it is built (up to 2000 window names per server run). Nothing is printed until you ask.

## More Console Messages

| Message | Meaning |
|---|---|
| `In window ..., ... fills its parent and is drawn after a button` | A full-size image covers buttons drawn before it and catches their clicks. Draw it earlier. |
| `Couldn't download ...` | An `EzImages` download failed or was too large |
| `A GIF could not be read` | The file isn't a GIF EZPZ can decode, or it breaks the size limits |
