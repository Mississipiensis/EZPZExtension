# EZPZExtension

**A UI framework and plugin toolkit for Rust servers on Oxide and Carbon.**

`Oxide.Ext.EZPZ.dll` lets plugins build CUI windows in plain C# instead of hand written JSON, and gives them a base class with typed configs, phrases and permissions. Once it is installed, any plugin can use it without a reference line.

- [Installing](#installing)
- [A first window](#a-first-window)
- [What is in it](#what-is-in-it)
- [Building from source](#building-from-source)
- [Full documentation](docs/README.md)

## Installing

Download from [Releases](https://github.com/Mississipiensis/EZPZExtension/releases). Each release has three builds:

| Build | Use it for |
|---|---|
| Unity | Oxide or Carbon on Unity |
| Ferrite | Oxide on Ferrite |
| Ferrite Carbon | Carbon on Ferrite |

**Oxide, with the updater (recommended).** Put [`updater/EZPZExtensionUpdater.cs`](updater/EZPZExtensionUpdater.cs) in `oxide/plugins`. It checks for a new release at start and every half hour, downloads the build for your engine and checks its SHA-256. The new copy waits beside the installed one and goes in place when the server shuts down, so the next start loads it. A first install loads at once. Run `ezpz.update` in the console to check right away.

**Oxide, by hand.** Stop the server, copy the build to `oxide/extensions/Oxide.Ext.EZPZ.dll`, and start it. Oxide builds from before December 2026 load extensions from `RustDedicated_Data/Managed` (Unity) or `oxide/.oxide` (Ferrite) instead.

**Carbon.** Copy the Unity build (Unity) or the Ferrite Carbon build (Ferrite) to `carbon/extensions/Oxide.Ext.EZPZ.dll`.

The console shows `EZPZExtension <version> by Mississipiensis loaded` when it is running.

## A first window

```csharp
using EZPZ;
using EZPZ.UI;
using Color = EZPZ.UI.Color;

namespace Oxide.Plugins
{
    [Info("Hello", "You", "1.0.0")]
    class Hello : EzPlugin
    {
        private CommandCallbackHandler _callbacks;

        private void OnServerInitialized() => _callbacks = new CommandCallbackHandler(this);

        [ChatCommand("hello")]
        private void CmdHello(BasePlayer player, string command, string[] args)
        {
            BaseContainer root = ImageContainer.Create("hello.ui", Layer.Overall, Anchor.Center, new Offset(-150f, -50f, 150f, 50f))
                .WithStyle(EzStyle.Background)
                .WithChildren(window =>
                {
                    TextContainer.Create(window, Anchor.FullStretch, new Offset(10f, 10f, -40f, -10f))
                        .WithText($"Hello, {player.displayName}")
                        .WithSize(18)
                        .WithAlignment(TextAnchor.MiddleLeft);

                    EzPrefab.CloseButton(window, Anchor.TopRight, new Offset(-30f, -30f, -5f, -5f))
                        .WithCallback(_callbacks, arg => EzUI.Destroy(player, "hello.ui"), $"{player.UserIDString}.close");
                })
                .NeedsCursor()
                .DestroyExisting();

            EzUI.Show(player, root);
        }
    }
}
```

Offsets are in the 1280 by 720 reference space. Give callbacks a unique name per player, like `{userid}.close`. [Getting Started](docs/getting-started.md) walks through it.

## What is in it

### UI (`EZPZ.UI`)

| Area | What you get | Docs |
|---|---|---|
| Windows | `ImageContainer`, `RawImageContainer`, `TextContainer`, `ButtonContainer`, `InputFieldContainer`, fluent setters, children by parent name, layers, styles (`EzStyle`), ready made pieces (`EzPrefab`), grid and list layouts with paging, scroll lists, tooltips | [Windows](docs/windows.md) |
| Showing and closing | `EzUI.Show`, `Destroy`, `DestroyAll` and `Send`, safe from any thread and routed through `CuiHelper`, so `CanUseUI` and `OnDestroyUI` still apply. Click and typing callbacks that only work from windows the player was shown | [Showing and Closing](docs/showing-and-closing.md) |
| Updating in place | `EzPatch` and `EzUI.Update` change text, fonts, colors, images, commands, outlines and positions without a redraw. `EzTabs` switches tabs the same way | [Updating in Place](docs/updating-in-place.md) |
| Text | Fonts, multi-line text (`SplitLines`), crisp text (`RedrawOnce`) and a warning for boxes too short for their text | [Text](docs/text.md) |
| HUD | `EzHud` places UI beside the game's HUD on every screen size, and hides it on death | [HUD](docs/hud.md) |
| Fades and toasts | `EzFade` for whole windows, `EzToast` in the game's own style with any colors, and a toast queue | [Fades and Toasts](docs/fades-and-toasts.md) |
| Templates | `EzTemplate` builds a window once and fills it per player | [Templates](docs/templates.md) |
| Animation and images | `EzAnimate` moves, colors, pulses and spins. `EzImages` loads images from the web and plays GIFs as flipbooks | [Animation and Images](docs/animation-and-images.md) |
| Controls | Confirm dialogs (`EzDialog`), click cooldowns and sounds, progress bars (`EzBar`), item slots (`EzSlot`) | [Controls](docs/controls.md) |
| Inputs and game UI | Search boxes, steppers, sliders, dropdowns, countdown bars, themes (`EzTheme`), UI size per player (`EzScale`), the game's vitals (`EzVitals`) and pie menus (`EzPie`), drag and drop | [Inputs and Game UI](docs/inputs-and-native-ui.md) |
| Admin tools | `ezpz.ui` shows what a player has open, `ezpz.ui usage` shows which windows send the most, `ezpz.ui layout` finds windows that run off the screen | [Troubleshooting](docs/troubleshooting.md) |

Each window is written into one reused buffer and sent as a single `AddUI` call. Default values are left out and generated names are short, so windows are smaller than hand written JSON. Mistakes are reported in plain words with the fix.

### Plugins (`EZPZ`)

- `EzPlugin`: a `RustPlugin` with typed, versioned config files, a phrase table and self registering `[EzPermission]` fields.
- `EzPlayerData<T>`: per-player settings that store only what differs from the defaults and reset after a set number of days away.
- Safe helpers for Clans, Friends, Economics, ServerRewards, ImageLibrary, ZoneManager, NoEscape, Kits, Spawns, PlaytimeTracker and PlayerDLCAPI.
- `player.HasPermission(...)`, `player.LocalizedMessage(...)` and `text.StripTags()`.
- Discord webhook messages and embeds (`EZPZ.Discord`).

See [Plugin Toolkit](docs/plugin-toolkit.md).

## Building from source

```
dotnet build -c Release                       # Unity
dotnet build -c Release -p:Engine=Ferrite     # Ferrite (needs the .NET 11 SDK)
```

Set these with `-p:Name=path/` or in an untracked `Directory.Build.props.user`:

| Property | What it points to |
|---|---|
| `RustManaged` | The folder with `Assembly-CSharp.dll` for that engine. |
| `OxideManaged` | The folder with the Unity `Oxide.Core.dll`, `Oxide.CSharp.dll` and `Oxide.Rust.dll`. Both engines build against it. |
| `CarbonManaged` | Optional, Ferrite only: Carbon's `carbon/managed` folder. Set it to build the Ferrite Carbon flavor. |
| `BuildRoot` | Optional: where `bin` and `obj` go. Defaults to `build`. |

## License

GNU General Public License, version 3, with the credit terms in [NOTICE.md](NOTICE.md). See [LICENSE](LICENSE).
