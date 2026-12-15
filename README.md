# EZPZExtension

**A UI framework and plugin toolkit for Rust servers on Oxide and Carbon.**

`Oxide.Ext.EZPZ.dll` lets plugins build CUI windows with fluent code instead of hand written JSON, and gives them a base class with typed configs, phrases and permissions.

| Build | Runs on |
|---|---|
| Unity (`netstandard2.1`) | Oxide or Carbon on Unity |
| Ferrite (`net11.0`) | Oxide on Ferrite |
| Ferrite Carbon (`net11.0`) | Carbon on Ferrite |

The full guide is in [docs](docs/README.md).

## What it provides

**UI (`EZPZ.UI`)**
- Containers: `BaseContainer`, `ImageContainer`, `RawImageContainer`, `TextContainer`, `ButtonContainer`, `InputFieldContainer`.
- Fluent setters such as `WithColor`, `WithText`, `WithStyle`, `WithIcon`, `WithPNG`, `WithCountdown`, `NeedsCursor` and `DestroyExisting`, with `WithChildren` for nesting.
- Click and typing callbacks through `CommandCallbackHandler`. Players can only run callbacks from windows they were shown, and callbacks are dropped when the window closes or the player leaves.
- Grid, vertical and horizontal layout groups with paging.
- The `EzStyle` look and ready made pieces in `EzPrefab`: window, panel, title, close button, text button, input box, toggle and pager.
- Every container can be created under a parent by name, to hang pieces off an element drawn earlier.
- `EzUI.Show` and `EzUI.Destroy`, which work from any thread and go through the host's `CuiHelper`, so `CanUseUI` and `OnDestroyUI` apply. `Show` returns false when the UI was blocked.
- `EzUI.Send` for JSON that is already built, and `EzUI.ToJson` to build it once for many players.
- In-place updates with `EzPatch` and `EzUI.Update`: change text, fonts, colors, images, icons, button commands, outlines and positions without redrawing.
- Confirm dialogs (`EzDialog`), click cooldowns and sounds, progress bars (`EzBar`) and item slots (`EzSlot`).
- Search boxes, steppers, sliders and dropdowns (`EzInputs`), countdown bars (`EzCountdown`), a toast queue, themes players can pick (`EzTheme`), UI size per player (`EzScale`) and phrases in windows.
- The game's own vitals entries (`EzVitals`) and pie menus (`EzPie`), and drag and drop with `WithDraggable`, `WithSlot`, `OnDrag` and `OnDrop`.
- `ezpz.ui usage` shows which windows send the most, and `ezpz.ui layout` finds windows that run off the screen.
- Scroll lists, tooltips, tabs that never redraw (`EzTabs`), animations by in-place updates (`EzAnimate`), images from the web and GIF flipbooks (`EzImages`), and an `ezpz.ui` admin command that shows what a player has open.
- Fades for whole windows (`EzFade`), toasts in the game's own style with any colors (`EzToast`), multi-line text (`SplitLines`), HUD placement that stays put on every screen (`EzHud`), hiding on death, and templates filled per player (`EzTemplate`).

**Plugins (`EZPZ`)**
- `EzPlugin`: a `RustPlugin` with typed, versioned config files, a phrase table and self registering `[EzPermission]` fields.
- `EzPlayerData<T>`: per-player settings that store only non-defaults and reset after a set number of days away.
- Safe helpers for Clans, Friends, Economics, ServerRewards, ImageLibrary, ZoneManager, NoEscape, Kits, Spawns, PlaytimeTracker and PlayerDLCAPI.
- `player.HasPermission(...)`, `player.LocalizedMessage(...)` and `text.StripTags()`.

**Discord (`EZPZ.Discord`)**
- Webhook messages and embeds.

## Why it is light

- Each window is written into one reused buffer and sent as a single `AddUI` call.
- Default values are left out of the JSON, and generated names are 16 characters, so a typical window is about 9% smaller.
- Mistakes are reported in plain words with the fix.

## Installing

**Oxide, with the updater:** put `updater/EZPZExtensionUpdater.cs` in `oxide/plugins`. On start, and every half hour after, it checks this repo's latest release. It downloads the right build and checks its SHA-256. The download waits beside the installed copy and goes in place when the server shuts down, so plugins keep compiling against the version that is running, and the next start loads the new one (a first install loads at once). It also moves a copy from the old folder to `oxide/extensions`. `ezpz.update` checks again.

**Oxide, by hand:** download the build for your engine from [Releases](https://github.com/Mississipiensis/EZPZExtension/releases), stop the server, copy it to `oxide/extensions/Oxide.Ext.EZPZ.dll`, and start it. Oxide builds from before December 2026 load it from `RustDedicated_Data/Managed` (Unity) or `oxide/.oxide` (Ferrite) instead.

**Carbon:** copy the Unity build (Unity) or the Ferrite Carbon build (Ferrite) to `carbon/extensions/Oxide.Ext.EZPZ.dll`.

The console shows `EZPZExtension <version> by Mississipiensis loaded` when it is running.

## Using it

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

Offsets are in the 1280 by 720 reference space. Give callbacks a unique name per player, like `{userid}.close`.

## Building

```
dotnet build -c Release                       # Unity
dotnet build -c Release -p:Engine=Ferrite     # Ferrite (needs the .NET 11 SDK)
```

Set these with `-p:Name=path/` or in an untracked `Directory.Build.props.user`:

- `RustManaged`: the folder with `Assembly-CSharp.dll` for that engine.
- `OxideManaged`: the folder with the Unity `Oxide.Core.dll`, `Oxide.CSharp.dll` and `Oxide.Rust.dll`. Both engines build against it.
- `CarbonManaged` (Ferrite, optional): Carbon's `carbon/managed` folder. Set it to build the Ferrite Carbon flavor.
- `BuildRoot` (optional): where `bin` and `obj` go. Defaults to `build`.

## License

GNU General Public License, version 3, with the credit terms in [NOTICE.md](NOTICE.md). See [LICENSE](LICENSE).
