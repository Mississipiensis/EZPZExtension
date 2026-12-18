# Animation and Images

## Animation

Rust's UI can only fade elements in and out on its own. Anything else that moves is animated by in-place updates: EZPZ sends a small patch several times a second, changing a position, size, rotation or color.

```csharp
EzAnimate.Move(player, "panel", Anchor.CenterRight, hidden, shown, 0.3f, Ease.Out);   // slide in
EzAnimate.ImageColor(player, "bar", red, green, 0.5f);                              // color change
EzAnimate.Pulse(player, "alert.dot", Color.White, red, 0.8f);                       // until stopped
EzAnimate.Spin(player, "loading", Anchor.Center, new Offset(-12f, -12f, 12f, 12f), 1f); // until stopped
EzAnimate.Stop(player, "loading");
```

Anything else can be animated with `Run`:

```csharp
EzAnimate.Run(player, "count", 1f, t => new[] { EzPatch.Text("count", ((int)(t * 100)).ToString()) });
```

- **Ease:** `Ease.Linear`, `Ease.Out` or `Ease.InOut`.
- **Rotation:** `EzPatch.Rect(name, anchor, offset, degrees)` turns an element around its middle.
- **Replacing:** the animation id is the element name for the helpers. Running another animation with the same id replaces it.
- **Stopping:** destroying the element with `EzUI.Destroy` or `DestroyAll` stops its animation.
- **Owner:** `Run`, `Pulse`, `Spin` and `EzFlipbook.Play` also take your plugin first (`EzAnimate.Spin(this, player, ...)`), so the animation stops when your plugin unloads, even if its UI is left up.
- **Limits:** at most 20 frames a second, at most 30 seconds for animations that don't loop, and at most 8 at once per player. Starting a ninth replaces the oldest.

Each frame is a small message to that player. That's fine for short effects on a few elements; don't animate large windows continuously.

## Images

`EzImages` stores images on the server the way the game stores sign and painting images. Each player downloads an image once, and windows show it with `WithPNG`:

```csharp
EzImages.Load("https://example.com/logo.png", id => _logo = id);   // null if it failed
ImageContainer.Create(window, anchor, offset).WithPNG(_logo);

string id = EzImages.Store(pngOrJpgBytes);                          // from bytes
```

- **Downloads:** they run in the background, and the callback runs on the main thread.
- **Cache:** a URL is downloaded only once per server start.
- **Limits:** 4 MB per image (`EzImages.MaxBytes`); PNG and JPG only.

## GIFs

A GIF is split into its frames, each frame is stored as an image, and the frames are swapped on a raw image:

```csharp
EzImages.LoadGif("https://example.com/spinner.gif", book =>
{
    _spinner = book;                              // null if it failed; arrives later, after download and decode
    if (_spinner == null || player == null || !player.IsConnected) return;
    var icon = RawImageContainer.Create("load.icon", "Overlay", Anchor.Center, new Offset(-32f, -32f, 32f, 32f)).WithPNG(_spinner.First);
    EzUI.Show(player, icon);
    _spinner.Play(player, "load.icon");           // loops until stopped or destroyed
    // _spinner.Play(player, "load.icon", loops: 2);
});
```

- **Callback:** `_spinner` stays null until the callback runs. Use it only after it is set.

- **Decoding:** it runs in the background, with no image library needed.
- **Timing:** the GIF's own frame times are kept, up to 20 frames a second.
- **Limits:** frames up to 256 on a side (`MaxGifSide`), up to 48 frames (`MaxGifFrames`), 4 MB per file.
- **Downloads:** every frame is downloaded once by each player who sees it, so keep GIFs small and short.
- **Other sources:** `EzImages.FromGif(bytes, callback)` works on bytes you already have.
