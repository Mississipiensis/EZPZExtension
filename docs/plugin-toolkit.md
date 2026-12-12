# Plugin Toolkit

`EzPlugin` is a `RustPlugin` with the plumbing most plugins write by hand.

## Configs

```csharp
class MyPlugin : EzPlugin
{
    private class ConfigData : BaseConfigData
    {
        [JsonProperty("Reset player settings after days offline (0 = never)")]
        public int ResetDays = 30;
    }

    protected override void PrepareConfigFile(ref ConfigurationFile file) => file = new ConfigurationFile<ConfigData>(Config);
    protected override T GenerateDefaultConfiguration<T>() => new ConfigData() as T;
    private ConfigData Settings => ConfigurationData as ConfigData;

    protected override void OnConfigurationUpdated(VersionNumber oldVersion)
    {
        // change older files here; the file is saved with the new version afterwards
    }
}
```

- **Missing file:** it's created from the defaults.
- **Version:** the file records which plugin version wrote it, so `OnConfigurationUpdated` can migrate older files.
- **Unreadable file:** a file that can't be read (a typo, a missing comma) is kept as `<name>.json.bad` before the defaults are written, and the console says so.

## Phrases

```csharp
protected override void PopulatePhrases() => m_Messages = new Dictionary<string, string>
{
    ["Saved"] = "Saved {0} items.",
};

player.ChatMessage(FormatString("Saved", player, count));
```

`GetString`, `FormatString`, `BroadcastToPlayer` and `BroadcastToServer` read the player's language. A phrase whose placeholders don't match its arguments is sent unformatted, with a warning.

## Permissions

```csharp
[EzPermission] private const string UsePerm = "myplugin.use";

if (player.HasPermission(UsePerm)) { ... }
```

Fields marked `[EzPermission]` are registered when the plugin loads. A plain `[Permission]` inside a plugin means Oxide's own attribute; `[EZPZ.Permission]` also works. `HasPermission` also works on a SteamID (`ulong` or `string`).

## Per-Player Data

Settings players change, kept small and tidy:

```csharp
public class Prefs { public bool ShowFeed = true; public int Volume = 5; }

private EzPlayerData<Prefs> _prefs;

private void Init() => _prefs = new EzPlayerData<Prefs>(this, "Prefs", purgeDays: Settings.ResetDays);
private void OnPlayerConnected(BasePlayer p) => _prefs.Touch(p.userID);
private void OnPlayerDisconnected(BasePlayer p) => _prefs.Touch(p.userID);
private void OnServerSave() => _prefs.Save();
private void Unload() => _prefs.Save();

Prefs prefs = _prefs.Get(player.userID);
prefs.ShowFeed = false;
_prefs.Set(player.userID, prefs);
```

- **Own file:** each plugin keeps its own file, `data/<plugin>/<name>.json`.
- **Defaults aren't stored:** only players whose settings differ from the defaults get a row. Setting everything back to default removes the row.
- **Last seen:** each row has a "last seen" time. `Touch` on connect and disconnect, so only real time away counts.
- **Purging:** rows of players away longer than the purge days go back to the defaults, at load and on every `Save`. 0 keeps them forever.
- **Writes:** the file is written only by `Save`, and only when something changed. Never save on every click.

`Get`, `Set`, `Reset`, `HasCustom`, `Touch`, `Purge`, `Save` and `Count` are the whole API.

## Integrations

Static helpers that call other plugins safely. When a plugin isn't loaded they return a sensible default instead of throwing.

| Helper | Calls |
|---|---|
| `Clans`, `AreClanMates` | Clans |
| `Friends`, `AreFriends` | Friends |
| `AreTeamMates` | The game's teams |
| `Economics`, `ServerRewards` | Balances |
| `ImageLibrary` | Stored images for `WithPNG` |
| `Kits`, `ZoneManager`, `NoEscape`, `Spawns`, `PlaytimeTracker` | Those plugins |
| `PlayerDlcApi` | Skin and item ownership; answers "not owned" when it gets no answer, so paid skins are never handed out by mistake |

Each helper has `IsLoaded`.

## Small Helpers

- `text.StripTags()`
- `player.LocalizedMessage(plugin, key, args)`
- `EzPlugin.FormatTime(seconds)`
- `EzPlugin.CurrentTime()`
- `ParseType<T>(string)` for enums

## Discord

`EZPZ.Discord` sends webhook messages and embeds over https.
