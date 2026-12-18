# Getting Started

## Installing

**Oxide, with the updater:** put `updater/EZPZExtensionUpdater.cs` in `oxide/plugins`. At server start, and every half hour while the server runs, it checks the latest release, downloads the build for your engine and checks its SHA-256. The download waits beside the installed copy as `Oxide.Ext.EZPZ.dll.new` and goes in place when the server shuts down cleanly with the updater loaded, so the next start loads it (a first install goes in place at once). After a crash or a hard kill, shut down cleanly once, or rename the .new file to Oxide.Ext.EZPZ.dll while the server is stopped. `ezpz.update` in the console checks again.

**Oxide, by hand:** download the build for your engine from Releases, stop the server, copy it to `oxide/extensions/Oxide.Ext.EZPZ.dll` and start it. Oxide builds from before December 2026 load it from `RustDedicated_Data/Managed` (Unity) or `oxide/.oxide` (Ferrite).

**Carbon:** copy the Unity build (Unity) or the Ferrite Carbon build (Ferrite) to `carbon/extensions/Oxide.Ext.EZPZ.dll`.

| Build | Runs on |
|---|---|
| `unity` | Oxide or Carbon on the Unity server |
| `ferrite` | Oxide on the Ferrite server |
| `ferrite-carbon` | Carbon on the Ferrite server |

The console shows `EZPZExtension <version> by Mississipiensis loaded` when it is running.

## A First Window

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
            ImageContainer window = ImageContainer.Create("hello", Layer.Overall, Anchor.Center, new Offset(-150f, -50f, 150f, 50f))
                .WithStyle(EzStyle.Background);
            window.DestroyExisting().NeedsCursor();

            TextContainer.Create(window, Anchor.FullStretch, new Offset(10f, 10f, -40f, -10f))
                .WithText($"Hello, {player.displayName}")
                .WithSize(18)
                .WithAlignment(TextAnchor.MiddleLeft);

            EzPrefab.CloseButton(window, Anchor.TopRight, new Offset(-30f, -30f, -5f, -5f))
                .WithCallback(_callbacks, arg => EzUI.Destroy(player, "hello"), "hello.close");

            EzUI.Show(player, window);
        }
    }
}
```

`Color`, `Anchor`, `Offset` and `Font` exist in the game too, so add `using Color = EZPZ.UI.Color;` (and the same for any other name the compiler reports as ambiguous).

## How It Fits Together

1. **Build:** create a root container with a name and a layer (or a parent element's name), then add children to it. Children are drawn in the order they are created, so later ones sit on top.
2. **Show:** `EzUI.Show` turns the whole window into one JSON message and sends it in one AddUI call. Buttons with callbacks are registered for that player only.
3. **Change:** for anything that changes while the window is open (a number, a tab color, a bar's length), send a patch with `EzUI.Update` instead of showing the window again.
4. **Close:** `EzUI.Destroy` (or `EzUI.DestroyAll` when parts fade out) removes it and forgets its callbacks.

Everything sizes on Rust's 1280x720 reference canvas: offsets are in those units, whatever the player's resolution.
