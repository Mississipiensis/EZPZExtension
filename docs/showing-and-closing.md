# Showing and Closing

## Show

```csharp
bool shown = EzUI.Show(player, window);          // one player
int count = EzUI.Show(BasePlayer.activePlayerList, window);   // many players, JSON built once
```

`Show` builds the window's JSON and sends it in one AddUI call through the server's own `CuiHelper`, the same path plugins' hand written CUI takes. So:

- **`CanUseUI` applies:** a plugin that blocks UI for a player (for example a "hide all modded UI" setting) blocks EZPZ windows too, and `Show` returns false.
- **Callbacks** on the window are registered only when it was actually sent.
- **Hosts that track UI** see EZPZ windows like any others.

`Show` returns false when the player is null, has no connection, or the UI was blocked. The many-player version returns how many got it.

## Destroy

```csharp
EzUI.Destroy(player, "shop");            // goes through CuiHelper, so OnDestroyUI fires
EzUI.DestroyAll(player, window);         // every part, children first, for fades
EzUI.DestroyAll(player, "a.child", "a"); // named parts, in the order given
```

`EzUI.Destroy` and `DestroyAll` forget the callbacks of the names they are given. A window closed any other way keeps its callbacks until the player leaves. That includes a `CloseOnPress` or `WithClose` button, a plain `CuiHelper.DestroyUi`, and destroying its parent. `DestroyAll` matters for fades: the client fades only the element it is told to destroy, so destroying only the root drops its children at once. See [Fades and Toasts](fades-and-toasts.md).

## DestroyExisting

`window.DestroyExisting()` makes the client remove the old copy of the window before drawing the new one, so showing it twice doesn't stack two copies. Its old callbacks are forgotten too. Don't use it for changes on a click; patch instead ([Updating in Place](updating-in-place.md)).

## Sending JSON You Built

```csharp
string json = EzUI.ToJson(window);    // build once
EzUI.Send(player, json);             // send many times, same path and hooks as Show
EzUI.Send(players, json);            // returns how many got it
```

Callbacks are not registered by `Send`; register them by showing the window once, or use buttons with plain `WithCommand`.

## Callbacks

```csharp
private CommandCallbackHandler _callbacks;
private void OnServerInitialized() => _callbacks = new CommandCallbackHandler(this);

ButtonContainer.Create(window, anchor, offset)
    .WithCallback(_callbacks, arg => Buy(player), $"{player.UserIDString}.buy");
```

- Each plugin gets one console command, `<plugin>.callback`. The button runs it with the callback's name.
- A player can only run callbacks from windows they were actually shown, so typing the command does nothing unless that player was shown the window. A window the client closed on its own can still be run until the window is destroyed through EzUI or the player leaves.
- Callbacks are dropped when the window is destroyed with `EzUI.Destroy` or `DestroyAll` (by that exact name), replaced with `DestroyExisting`, or the player leaves (checked once a minute). Callbacks that buy, give or change something should check the player's state themselves.
- Callbacks without a name only last for two shows of their window, so a window shown again and again doesn't pile them up.
- Names are cleaned to letters, digits, `.`, `_` and `-`, up to 128 characters. An empty name gets a random one.
- Input fields pass the typed text in `arg.Args[1]` onward.

## Threads

`Show`, `Destroy`, `DestroyAll`, `Send` and `Update` work from any thread. Calls from another thread move to the next server frame, because the game only sends from the main thread; those return true (or 0 for the many-player versions) since the result isn't known yet. `EzUI.ToJson` and `EzPatch.ToJson` run on any thread directly.
