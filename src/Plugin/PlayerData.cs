// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oxide.Core;
using Oxide.Core.Configuration;
using Oxide.Core.Plugins;

namespace EZPZ
{
    // Per-player settings that keep the data file small. Only players whose settings differ from the
    // defaults get a row, each row has a "last seen" time, rows of players away longer than the purge
    // days go back to the defaults, and the file is written only when something changed.
    //
    //   private EzPlayerData<Prefs> _prefs;
    //   void Init() => _prefs = new EzPlayerData<Prefs>(this, "Prefs", purgeDays: config.ResetAfterDays);
    //   void OnPlayerConnected(BasePlayer p) => _prefs.Touch(p.userID);
    //   void OnPlayerDisconnected(BasePlayer p) => _prefs.Touch(p.userID);
    //   void OnServerSave() => _prefs.Save();
    //   void Unload() => _prefs.Save();
    //
    //   Prefs p = _prefs.Get(player.userID);  p.ShowFeed = false;  _prefs.Set(player.userID, p);
    public sealed class EzPlayerData<T> where T : class, new()
    {
        private sealed class Row
        {
            [JsonProperty("last seen")] public long LastSeen;
            [JsonProperty("data")] public T Data;
        }

        private readonly DynamicConfigFile _file;
        private readonly string _defaults;
        private Dictionary<ulong, Row> _rows = new Dictionary<ulong, Row>();
        private bool _dirty;

        // Days away after which a player's settings go back to the defaults; 0 keeps them forever.
        public int PurgeDays { get; set; }

        // The file is oxide/data/<plugin>/<name>.json (or the host's data folder).
        public EzPlayerData(Plugin plugin, string name = "PlayerData", int purgeDays = 30)
        {
            if (plugin == null) throw new ArgumentNullException(nameof(plugin), "EzPlayerData needs the plugin that owns it; pass this.");
            PurgeDays = Math.Max(0, purgeDays);
            _defaults = JsonConvert.SerializeObject(new T());
            _file = Interface.Oxide.DataFileSystem.GetFile($"{plugin.Name}/{(string.IsNullOrEmpty(name) ? "PlayerData" : name)}");
            Load();
        }

        public int Count => _rows.Count;

        // The player's settings: their own copy when they have one, otherwise a fresh default. Change it
        // and pass it to Set; changes to a default copy are not kept until then.
        public T Get(ulong playerId) => _rows.TryGetValue(playerId, out Row row) && row.Data != null ? row.Data : new T();

        public bool HasCustom(ulong playerId) => _rows.ContainsKey(playerId);

        // Stores the player's settings, or drops their row when the settings equal the defaults.
        public void Set(ulong playerId, T data)
        {
            if (data == null || JsonConvert.SerializeObject(data) == _defaults)
            {
                if (_rows.Remove(playerId)) _dirty = true;
                return;
            }
            _rows[playerId] = new Row { LastSeen = Now(), Data = data };
            _dirty = true;
        }

        public void Reset(ulong playerId)
        {
            if (_rows.Remove(playerId)) _dirty = true;
        }

        // Records that the player is here now; call it when they connect and disconnect, so only real
        // time away counts toward the purge. Players who are online right now are never purged.
        public void Touch(ulong playerId)
        {
            if (!_rows.TryGetValue(playerId, out Row row)) return;
            row.LastSeen = Now();
            _dirty = true;
        }

        // Returns rows of players away longer than PurgeDays to the defaults, skipping anyone online. Save calls it.
        public int Purge()
        {
            if (PurgeDays <= 0 || _rows.Count == 0) return 0;
            long cutoff = Now() - PurgeDays * 86400L;
            List<ulong> stale = null;
            HashSet<ulong> online = null;
            foreach (KeyValuePair<ulong, Row> pair in _rows)
            {
                if (pair.Value.LastSeen >= cutoff) continue;
                if (online == null)
                {
                    online = new HashSet<ulong>();
                    foreach (BasePlayer p in BasePlayer.activePlayerList) if (p != null) online.Add(p.EzId());
                }
                if (online.Contains(pair.Key)) continue; // still connected; their disconnect Touch starts the away clock
                (stale ??= new List<ulong>()).Add(pair.Key);
            }
            if (stale == null) return 0;
            foreach (ulong id in stale) _rows.Remove(id);
            _dirty = true;
            return stale.Count;
        }

        // Purges, then writes the file only if something changed. Call it from OnServerSave and Unload.
        public void Save()
        {
            Purge();
            if (!_dirty) return;
            _file.WriteObject(_rows);
            _dirty = false;
        }

        private void Load()
        {
            try
            {
                if (_file.Exists()) _rows = _file.ReadObject<Dictionary<ulong, Row>>() ?? new Dictionary<ulong, Row>();
            }
            catch (Exception ex)
            {
                // The next save writes over it, so keep the damaged file to fix and copy back.
                string backup = _file.Filename + ".bad";
                try { System.IO.File.Copy(_file.Filename, backup, true); } catch { backup = null; }
                Interface.Oxide.LogWarning($"[EZPZ] {_file.Filename} could not be read, so everyone starts on the defaults: {ex.Message}"
                    + (backup != null ? $" The file was kept as {backup}." : ""));
                _rows = new Dictionary<ulong, Row>();
            }
            // A row with no data or with default data is not needed.
            List<ulong> empty = null;
            foreach (KeyValuePair<ulong, Row> pair in _rows)
                if (pair.Value?.Data == null || JsonConvert.SerializeObject(pair.Value.Data) == _defaults) (empty ??= new List<ulong>()).Add(pair.Key);
            if (empty != null) { foreach (ulong id in empty) _rows.Remove(id); _dirty = true; }
            if (Purge() > 0) _dirty = true;
        }

        private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
