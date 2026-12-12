# EZPZExtension Documentation

EZPZExtension is an extension DLL for Rust servers on Oxide and Carbon. Once it is installed, any plugin can use two toolkits without a reference line:

- **`EZPZ.UI`** builds CUI windows in plain C# instead of hand written JSON, and covers clicks, in-place updates, fades, toasts and HUD placement.
- **`EZPZ`** gives plugins a base class, `EzPlugin`, with typed config files, phrases, self registering permissions, per-player data and safe helpers for common plugins.

## Pages

| Page | What it covers |
|---|---|
| [Getting Started](getting-started.md) | Installing, a first window, how the pieces fit together |
| [Windows](windows.md) | Containers, anchors and offsets, layers, styles, prefabs, layouts, paging, scroll lists, tooltips |
| [Showing and Closing](showing-and-closing.md) | `EzUI.Show`, `Destroy`, `DestroyAll`, `Send`, callbacks, threads, hooks |
| [Updating in Place](updating-in-place.md) | `EzPatch` and `EzUI.Update`, tabs that never redraw (`EzTabs`) |
| [Text](text.md) | Fonts, sizes, line breaks with `SplitLines`, crisp text with `RedrawOnce`, the short-box warning |
| [HUD](hud.md) | Placing UI next to the game's HUD with `EzHud`, the belt slot look, hiding on death |
| [Fades and Toasts](fades-and-toasts.md) | `EzFade`, `DestroyAll`, the game's toasts with `EzToast` |
| [Templates](templates.md) | Building a window once and filling in `%TOKENS%` per player |
| [Animation and Images](animation-and-images.md) | `EzAnimate` moves, colors, pulses and spins; images from the web; GIF flipbooks |
| [Ready-Made Controls](controls.md) | Confirm dialogs, click cooldowns and sounds, progress bars, item slots |
| [Inputs and the Game's Own UI](inputs-and-native-ui.md) | Search boxes, steppers, sliders, dropdowns, countdown bars, the toast queue, themes, UI size per player, phrases, the game's vitals and pie menus, drag and drop |
| [Plugin Toolkit](plugin-toolkit.md) | `EzPlugin`: configs, phrases, permissions, per-player data, integrations, Discord |
| [Troubleshooting](troubleshooting.md) | Common mistakes and what the warnings mean |

## Versions

Each release on the [Releases](https://github.com/Mississipiensis/EZPZExtension/releases) page has notes on what changed. The JSON that existing windows produce only changes when the notes say so.
