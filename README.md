# EZPZExtension

A UI framework and plugin toolkit for Rust servers on Oxide and Carbon.

Install `Oxide.Ext.EZPZ.dll` once and any plugin can build CUI windows in plain C# instead of hand written JSON. Plugins also get a base class with typed configs, phrases and permissions.

## Installing

Grab the build for your server from [Releases](https://github.com/Mississipiensis/EZPZExtension/releases): **Unity** for Oxide or Carbon on Unity, **Ferrite** for Oxide on Ferrite, **Ferrite Carbon** for Carbon on Ferrite.

- **Easiest (Oxide):** drop [`updater/EZPZExtensionUpdater.cs`](updater/EZPZExtensionUpdater.cs) into `oxide/plugins`. It installs the extension and keeps it up to date. New versions load at your next restart.
- **By hand (Oxide):** stop the server, copy the build to `oxide/extensions/Oxide.Ext.EZPZ.dll`, start it.
- **Carbon:** copy it to `carbon/extensions/Oxide.Ext.EZPZ.dll`.

You'll see `EZPZExtension <version> by Mississipiensis loaded` in the console.

## A first window

```csharp
[ChatCommand("hello")]
private void CmdHello(BasePlayer player, string command, string[] args)
{
    BaseContainer window = ImageContainer.Create("hello.ui", Layer.Overall, Anchor.Center, new Offset(-150f, -50f, 150f, 50f))
        .WithStyle(EzStyle.Background)
        .WithChildren(w =>
        {
            TextContainer.Create(w, Anchor.FullStretch, new Offset(10f, 10f, -40f, -10f))
                .WithText($"Hello, {player.displayName}")
                .WithSize(18);

            EzPrefab.CloseButton(w, Anchor.TopRight, new Offset(-30f, -30f, -5f, -5f))
                .WithCallback(_callbacks, arg => EzUI.Destroy(player, "hello.ui"), $"{player.UserIDString}.close");
        })
        .NeedsCursor()
        .DestroyExisting();

    EzUI.Show(player, window);
}
```

[Getting Started](docs/getting-started.md) has the full plugin around it.

## What's in it

- **Windows** with layouts, paging, scroll lists, tooltips and ready made pieces.
- **Updates in place**, so text, colors, images and positions change without a redraw. Tabs switch the same way.
- **Crisp text** on first open, with no work from the plugin.
- **Controls:** dialogs, progress bars, item slots, search boxes, sliders, dropdowns and countdowns.
- **The game's own look:** toasts, vitals, pie menus and HUD placement that holds on every screen size.
- **Fades, animations, web images and GIFs.**
- **A plugin base class** with configs, phrases, permissions, per-player data and safe helpers for popular plugins.
- **Discord webhooks.**
- **Admin commands** that show what each player has open and which windows cost the most.

Everything is explained in the [docs](docs/README.md).

## Building

```
dotnet build -c Release                       # Unity
dotnet build -c Release -p:Engine=Ferrite     # Ferrite (needs the .NET 11 SDK)
```

Point `RustManaged` and `OxideManaged` at your server's managed folders (with `-p:` or in `Directory.Build.props.user`). Set `CarbonManaged` too for the Ferrite Carbon build.

## License

GPL 3.0 with the credit terms in [NOTICE.md](NOTICE.md).
