// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Reflection;
using Oxide.Core;
using Oxide.Core.Configuration;
using Oxide.Core.Plugins;
using Oxide.Plugins;

namespace EZPZ
{
    // Marks a const string field as a permission, which is registered when the plugin loads.
    // Plugins live in Oxide.Plugins, where a bare [Permission] means Oxide's own attribute, so use [EzPermission].
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class EzPermissionAttribute : Attribute { }

    // The older name, kept so [EZPZ.Permission] fields still register.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class PermissionAttribute : Attribute { }

    // A RustPlugin with typed, versioned config files, a phrase table, permission fields and
    // ready made helpers for the common integration plugins.
    public abstract class EzPlugin : RustPlugin
    {
        #region Config

        // A config file whose contents are a typed object. Plugins create one in PrepareConfigFile
        // (or OnLoadConfig) with new ConfigurationFile<ConfigData>(Config).
        public abstract class ConfigurationFile
        {
            protected readonly DynamicConfigFile File;

            protected ConfigurationFile(DynamicConfigFile file) { File = file; }

            public abstract BaseConfigData Data { get; set; }

            // Reads the file. Returns false when it is missing or can't be read.
            public abstract bool Load();

            public abstract void Save();

            // Fills Data with the plugin's defaults.
            public abstract void Create(EzPlugin plugin);
        }

        public class ConfigurationFile<T> : ConfigurationFile where T : BaseConfigData
        {
            private T m_ConfigData;

            public ConfigurationFile(DynamicConfigFile file) : base(file) { }

            public override BaseConfigData Data
            {
                get => m_ConfigData;
                set => m_ConfigData = value as T;
            }

            public override bool Load()
            {
                if (File == null || !File.Exists()) return false;
                try
                {
                    m_ConfigData = File.ReadObject<T>();
                    return m_ConfigData != null;
                }
                catch (Exception ex)
                {
                    // The defaults are written over it next, so keep the admin's file to fix and copy back.
                    string backup = File.Filename + ".bad";
                    try { System.IO.File.Copy(File.Filename, backup, true); } catch { backup = null; }
                    Interface.Oxide.LogError($"Config file {File.Filename} could not be read, so the defaults are used: {ex.Message}"
                        + (backup != null ? $" Your file was kept as {backup}." : ""));
                    return false;
                }
            }

            public override void Save()
            {
                if (File != null && m_ConfigData != null) File.WriteObject(m_ConfigData, false);
            }

            public override void Create(EzPlugin plugin) => m_ConfigData = plugin.GenerateDefaultConfiguration<T>();
        }

        // Base for typed config objects. Version records which plugin version last wrote the file,
        // so OnConfigurationUpdated can migrate older files.
        public class BaseConfigData
        {
            public VersionNumber Version { get; set; }
        }

        protected ConfigurationFile m_ConfigurationFile;

        protected BaseConfigData ConfigurationData
        {
            get => m_ConfigurationFile?.Data;
            set { if (m_ConfigurationFile != null) m_ConfigurationFile.Data = value; }
        }

        // Override one of these two to create the typed config file.
        protected virtual void PrepareConfigFile(ref ConfigurationFile configurationFile) { }

        protected virtual ConfigurationFile OnLoadConfig(ref ConfigurationFile configurationFile) => configurationFile;

        protected virtual T GenerateDefaultConfiguration<T>() where T : BaseConfigData => null;

        // Called when the file was written by an older version. Change what's needed on ConfigurationData.
        protected virtual void OnConfigurationUpdated(VersionNumber oldVersion) { }

        private bool _fileWasMissing;

        protected override void LoadConfig()
        {
            _fileWasMissing = false;
            base.LoadConfig();
            PrepareConfigFile(ref m_ConfigurationFile);
            if (m_ConfigurationFile == null) m_ConfigurationFile = OnLoadConfig(ref m_ConfigurationFile) ?? m_ConfigurationFile;
            if (m_ConfigurationFile == null) return;

            if (_fileWasMissing || !m_ConfigurationFile.Load())
            {
                m_ConfigurationFile.Create(this);
                if (m_ConfigurationFile.Data == null)
                {
                    Log(LogKind.Error, "GenerateDefaultConfiguration returned nothing, so there is no config. Override it to return your config's defaults.");
                    return;
                }
                m_ConfigurationFile.Data.Version = Version;
                m_ConfigurationFile.Save();
                return;
            }

            UpdateConfigValues(m_ConfigurationFile.Data.Version);
        }

        protected virtual void UpdateConfigValues(VersionNumber fileVersion)
        {
            if (fileVersion >= Version) return;
            MethodInfo hook = GetType().GetMethod(nameof(OnConfigurationUpdated), BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (hook != null && hook.DeclaringType != typeof(EzPlugin))
                Log(LogKind.Info, $"Updating config from version {fileVersion} to {Version}.");
            OnConfigurationUpdated(fileVersion);
            if (ConfigurationData != null) ConfigurationData.Version = Version;
            SaveConfiguration();
        }

        protected override void LoadDefaultConfig()
        {
            _fileWasMissing = true;
            base.LoadDefaultConfig();
        }

        protected void SaveConfiguration() => m_ConfigurationFile?.Save();

        #endregion

        #region Phrases

        // English phrases. Either fill m_Messages in PopulatePhrases or override Messages.
        protected Dictionary<string, string> m_Messages;

        protected virtual void PopulatePhrases() { }

        protected virtual Dictionary<string, string> Messages => m_Messages;

        protected override void LoadDefaultMessages()
        {
            PopulatePhrases();
            Dictionary<string, string> messages = Messages;
            if (messages != null && messages.Count > 0) HostLibraries.RegisterMessages(messages, this);
            base.LoadDefaultMessages();
        }

        public string GetString(string key, BasePlayer player = null) => HostLibraries.GetMessage(key, this, player != null ? player.UserIDString : null);

        public string GetString(string key, string playerId) => HostLibraries.GetMessage(key, this, playerId);

        public string GetString(string key, ulong playerId) => HostLibraries.GetMessage(key, this, playerId.ToString());

        public string FormatString(string key, BasePlayer player, params object[] args) => Format(GetString(key, player), args);

        public string FormatString(string key, string playerId, params object[] args) => Format(GetString(key, playerId), args);

        public string FormatString(string key, ulong playerId, params object[] args) => Format(GetString(key, playerId), args);

        private readonly HashSet<string> _badPhraseWarned = new HashSet<string>();

        private string Format(string text, object[] args)
        {
            if (args == null || args.Length == 0) return text;
            try
            {
                return string.Format(text, args);
            }
            catch (FormatException)
            {
                // Warn once per phrase, not once per player per send.
                bool first;
                lock (_badPhraseWarned) first = _badPhraseWarned.Add(text ?? string.Empty);
                if (first) Log(LogKind.Warning, $"The phrase \"{text}\" doesn't match its {args.Length} argument(s); check the placeholders in the lang file.");
                return text;
            }
        }

        // Sends a localized chat message to one player.
        public void BroadcastToPlayer(BasePlayer player, string key, ulong iconId = 0UL, params object[] args)
        {
            if (player == null) return;
            player.SendConsoleCommand("chat.add", 2, iconId, FormatString(key, player, args));
        }

        public void BroadcastToServer(string key, ulong iconId = 0UL, params object[] args)
        {
            foreach (BasePlayer player in BasePlayer.activePlayerList) BroadcastToPlayer(player, key, iconId, args);
        }

        #endregion

        #region Loading

        public override void HandleAddedToManager(PluginManager manager)
        {
            RegisterPermissionFields();
            base.HandleAddedToManager(manager);
        }

        private void RegisterPermissionFields()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;
            foreach (FieldInfo field in GetType().GetFields(flags))
            {
                if (field.FieldType != typeof(string) || !(field.IsDefined(typeof(EzPermissionAttribute), false) || field.IsDefined(typeof(PermissionAttribute), false))) continue;
                string perm = (field.IsLiteral ? field.GetRawConstantValue() : field.GetValue(field.IsStatic ? null : this)) as string;
                if (string.IsNullOrEmpty(perm) || HostLibraries.PermissionExists(perm, this)) continue;
                HostLibraries.RegisterPermission(perm, this);
            }
        }

        #endregion

        #region Helpers

        private enum LogKind { Info, Warning, Error }

        // Writes "[Title] message" like Puts, PrintWarning and PrintError do. Those differ in shape
        // between Oxide hosts, while the core log calls are the same everywhere.
        private void Log(LogKind kind, string message)
        {
            switch (kind)
            {
                case LogKind.Error: Interface.Oxide.LogError("[{0}] {1}", Title, message); break;
                case LogKind.Warning: Interface.Oxide.LogWarning("[{0}] {1}", Title, message); break;
                default: Interface.Oxide.LogInfo("[{0}] {1}", Title, message); break;
            }
        }

        public enum TimeFlags { Hours = 1, Minutes = 2, Seconds = 4 }

        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Seconds since the Unix epoch, for cooldowns that survive restarts.
        public static double CurrentTime() => DateTime.UtcNow.Subtract(Epoch).TotalSeconds;

        // "1d 2h 3m 4s", leaving out leading zero parts.
        public static string FormatTime(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) seconds = 0;
            else if (seconds > 9e11) seconds = 9e11; // TimeSpan.FromSeconds overflows near 9.22e11 (also covers +Infinity and double.MaxValue)
            TimeSpan t = TimeSpan.FromSeconds(seconds);
            if (t.Days > 0) return $"{t.Days}d {t.Hours}h {t.Minutes}m {t.Seconds}s";
            if (t.Hours > 0) return $"{t.Hours}h {t.Minutes}m {t.Seconds}s";
            if (t.Minutes > 0) return $"{t.Minutes}m {t.Seconds}s";
            return $"{t.Seconds}s";
        }

        public static T ParseType<T>(string value) where T : struct
        {
            if (typeof(T).IsEnum && Enum.TryParse(value, true, out T result)) return result;
            try { return (T)Convert.ChangeType(value, typeof(T)); }
            catch { return default; }
        }

        public static bool FlagContains<T>(T flags, T flag) where T : Enum => flags.HasFlag(flag);

        public bool AreClanMates(ulong playerId, ulong otherId, bool includeAllies = false)
            => includeAllies ? Clans.IsMemberOrAlly(playerId, otherId) : Clans.IsClanMember(playerId, otherId);

        public bool AreTeamMates(ulong playerId, ulong otherId)
        {
            RelationshipManager.PlayerTeam team = RelationshipManager.ServerInstance?.FindPlayersTeam(playerId);
            return team != null && team.members.Contains(otherId);
        }

        public bool AreFriends(ulong playerId, ulong otherId) => Friends.AreFriends(playerId, otherId);

        #endregion

        #region Integrations

        public static Integrations.KitsHelper Kits { get; } = new Integrations.KitsHelper();
        public static Integrations.ImageLibraryHelper ImageLibrary { get; } = new Integrations.ImageLibraryHelper();
        public static Integrations.ZoneManagerHelper ZoneManager { get; } = new Integrations.ZoneManagerHelper();
        public static Integrations.ServerRewardsHelper ServerRewards { get; } = new Integrations.ServerRewardsHelper();
        public static Integrations.EconomicsHelper Economics { get; } = new Integrations.EconomicsHelper();
        public static Integrations.PlaytimeTrackerHelper PlaytimeTracker { get; } = new Integrations.PlaytimeTrackerHelper();
        public static Integrations.ClansHelper Clans { get; } = new Integrations.ClansHelper();
        public static Integrations.FriendsHelper Friends { get; } = new Integrations.FriendsHelper();
        public static Integrations.NoEscapeHelper NoEscape { get; } = new Integrations.NoEscapeHelper();
        public static Integrations.SpawnsHelper Spawns { get; } = new Integrations.SpawnsHelper();
        public static Integrations.PlayerDlcApiHelper PlayerDlcApi { get; } = new Integrations.PlayerDlcApiHelper();

        #endregion
    }
}
