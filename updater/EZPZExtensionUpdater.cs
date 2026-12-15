// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Oxide.Core;
#if FERRITE
using Ferrite;
using Ferrite.Networking;
#else
using UnityEngine;
using UnityEngine.Networking;
#endif

namespace Oxide.Plugins
{
    [Info("EZPZExtensionUpdater", "Mississipiensis", "1.0.8")]
    [Description("Keeps Oxide.Ext.EZPZ.dll up to date. Downloads new releases ahead of time and checks them, so the next restart loads them.")]
    public class EZPZExtensionUpdater : CovalencePlugin
    {
        private const string ManifestUrl = "https://github.com/Mississipiensis/EZPZExtension/releases/latest/download/latest.json";
        private const string FileName = "Oxide.Ext.EZPZ.dll";

        private class Manifest
        {
            [JsonProperty("version")] public string Version;
            [JsonProperty("unity")] public Build Unity;
            [JsonProperty("ferrite")] public Build Ferrite;
            [JsonProperty("source")] public string Source;
        }

        private class Build
        {
            [JsonProperty("file")] public string File;
            [JsonProperty("sha256")] public string Sha256;
        }

        private bool _busy;
        private string _staged;
        private bool _reported;

        // How often to look for a new release while the server runs, in seconds.
        private const float CheckInterval = 1800f;

        // Checks at boot and then every half hour. A running copy can't be swapped, so a new release is put in place
        // ahead of time and the next restart, whenever it happens, loads it. ezpz.update checks any time.
        private void OnServerInitialized()
        {
            Check();
            timer.Every(CheckInterval, Check);
        }

        [Command("ezpz.update")]
        private void CmdUpdate(Core.Libraries.Covalence.IPlayer player, string command, string[] args)
        {
            if (!player.IsServer && !player.IsAdmin) return;
            Check(player);
        }

        private static bool IsFerrite => File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? ".", "ferrite-server.dll"))
            || AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "ferrite-server");

        // Where older Oxide builds load extensions from: oxide/.oxide on Ferrite, RustDedicated_Data/Managed on Unity.
        private static string LegacyFolder => IsFerrite
            ? Path.Combine(Interface.Oxide.RootDirectory, "oxide", ".oxide")
            : Path.Combine(Interface.Oxide.RootDirectory, "RustDedicated_Data", "Managed");

        // Newer Oxide builds load extensions from oxide/extensions (UserExtensionDirectory) and warn about them anywhere
        // else. The folder is used when Oxide reports it or when it already exists.
        private static string UserFolder
        {
            get
            {
                string dir = Interface.Oxide.GetType().GetProperty("UserExtensionDirectory")?.GetValue(Interface.Oxide, null) as string;
                if (!string.IsNullOrEmpty(dir)) return dir;
                dir = Path.Combine(Interface.Oxide.InstanceDirectory, "extensions");
                return Directory.Exists(dir) ? dir : null;
            }
        }

        private static string ExtensionFolder => UserFolder ?? LegacyFolder;

        // Copies the extension from the old folder to oxide/extensions, so Oxide loads it from there after the next
        // restart. The old copy is only renamed once the server no longer runs from it: plugins compile against the
        // file the running extension came from, so taking it away mid-run stops them from recompiling.
        // Returns the path of the copy that will load.
        private string MoveFromLegacyFolder(string target)
        {
            string legacy = Path.Combine(LegacyFolder, FileName);
            if (string.Equals(Path.GetFullPath(legacy), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase) || !File.Exists(legacy))
            {
                return target;
            }
            try
            {
                if (!File.Exists(target))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(legacy, target);
                    Puts($"Copied {FileName} to {Path.GetDirectoryName(target)}, where Oxide loads extensions now. It loads from there at the next restart.");
                    return target;
                }
                if (RunningFrom(target)) RetireLegacyCopy();
                return target;
            }
            catch (Exception ex)
            {
                PrintWarning($"Couldn't move {legacy} to {Path.GetDirectoryName(target)} ({ex.Message}). Move it there while the server is stopped.");
                return File.Exists(target) ? target : legacy;
            }
        }

        // At shutdown no plugin compiles any more, so the old copy can go: the next start loads the one in
        // oxide/extensions and nothing warns about two copies.
        private void OnServerShutdown() => RetireLegacyCopy();

        // Renames the copy in the old folder to .old once oxide/extensions has one.
        private void RetireLegacyCopy()
        {
            string folder = UserFolder;
            if (folder == null) return;
            string legacy = Path.Combine(LegacyFolder, FileName);
            string target = Path.Combine(folder, FileName);
            if (string.Equals(Path.GetFullPath(legacy), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase) || !File.Exists(legacy) || InstalledVersion(target) == null) return;
            try
            {
                string old = legacy + ".old";
                if (File.Exists(old)) File.Delete(old);
                File.Move(legacy, old);
                Puts($"Renamed the unused copy in {LegacyFolder} to {FileName}.old. The extension loads from {folder}.");
            }
            catch (Exception ex)
            {
                PrintWarning($"Couldn't rename {legacy} ({ex.Message}). Delete it while the server is stopped.");
            }
        }

        // True only when the running extension is known to have loaded from this file.
        private static bool RunningFrom(string path)
        {
            try
            {
                string location = Interface.Oxide.GetExtension("EZPZ")?.GetType().Assembly.Location;
                return !string.IsNullOrEmpty(location) && string.Equals(Path.GetFullPath(location), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private void Check() => Check(null);

        private void Check(Core.Libraries.Covalence.IPlayer caller)
        {
            if (_busy)
            {
                caller?.Reply("Already checking for an update.");
                return;
            }
            _busy = true;
            webrequest.Enqueue(ManifestUrl, null, (code, body) =>
            {
                try
                {
                    OnManifest(code, body, caller);
                }
                catch (Exception ex)
                {
                    PrintWarning($"Update check failed: {ex.Message}");
                    _busy = false;
                }
            }, this);
        }

        private void OnManifest(int code, string body, Core.Libraries.Covalence.IPlayer caller)
        {
            if (code != 200 || string.IsNullOrEmpty(body))
            {
                if (caller != null) caller.Reply($"Couldn't reach the update server (HTTP {code}).");
                _busy = false;
                return;
            }

            Manifest manifest = JsonConvert.DeserializeObject<Manifest>(body);
            Build build = IsFerrite ? manifest?.Ferrite : manifest?.Unity;
            if (manifest == null || build == null || string.IsNullOrEmpty(build.File) || !TryParse(manifest.Version, out System.Version latest))
            {
                PrintWarning("The update manifest is incomplete, so nothing was downloaded.");
                _busy = false;
                return;
            }

            string target = Path.Combine(ExtensionFolder, FileName);
            System.Version installed = InstalledVersion(MoveFromLegacyFolder(target));
            if (installed != null && installed >= latest)
            {
                // The file on disk may be a staged update the server hasn't loaded yet.
                string status = _staged != null
                    ? $"EZPZExtension {_staged} is ready. Restart the server to use it."
                    : $"EZPZExtension {installed.ToString(installed.Revision > 0 ? 4 : 3)} is up to date.";
                // Said once at boot and whenever someone asks; the half-hourly checks stay quiet.
                if (caller != null) caller.Reply(status);
                else if (!_reported) Puts(status);
                _reported = true;
                _busy = false;
                return;
            }
            if (_staged == manifest.Version)
            {
                _busy = false;
                return;
            }

            string url = Uri.IsWellFormedUriString(build.File, UriKind.Absolute) ? build.File : new Uri(new Uri(ManifestUrl), build.File).ToString();
            ServerMgr.Instance.StartCoroutine(Download(url, build.Sha256, target, manifest.Version, installed));
        }

        private IEnumerator Download(string url, string sha256, string target, string version, System.Version installed)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();
                _busy = false;
                if (request.result != UnityWebRequest.Result.Success)
                {
                    PrintWarning($"Downloading EZPZExtension {version} failed: {request.error}");
                    yield break;
                }

                byte[] data = request.downloadHandler.data;
                string hash = Sha256(data);
                if (string.IsNullOrEmpty(sha256) || !hash.Equals(sha256, StringComparison.OrdinalIgnoreCase))
                {
                    PrintWarning($"The downloaded EZPZExtension {version} doesn't match its published checksum, so it was thrown away.");
                    yield break;
                }

                // The running copy is locked on Windows, so the new one is written beside it and swapped in.
                string temp = target + ".new";
                string old = target + ".old";
                bool written = false;
                try
                {
                    File.WriteAllBytes(temp, data);
                    written = true;
                    if (File.Exists(target))
                    {
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(target, old);
                    }
                    File.Move(temp, target);
                }
                catch (Exception ex)
                {
                    // Never leave the server without the extension: put the old copy back if it was moved.
                    try { if (!File.Exists(target) && File.Exists(old)) File.Move(old, target); } catch { }
                    if (!written)
                    {
                        try { File.Delete(temp); } catch { }
                        PrintWarning($"EZPZExtension {version} was downloaded but couldn't be saved ({ex.Message}). Nothing was changed.");
                    }
                    else
                    {
                        PrintWarning($"EZPZExtension {version} was downloaded but couldn't be put in place ({ex.Message}). It is saved as {temp}; rename it to {FileName} while the server is stopped.");
                    }
                    yield break;
                }

                _staged = version;

                // A first install can start right away: nothing old is loaded yet, so load the
                // extension now and then the plugins that were waiting for it.
                if (installed == null && Interface.Oxide.GetExtension("EZPZ") == null && LoadNow())
                {
                    Puts($"EZPZExtension {version} is installed and loaded. Loading the plugins that need it.");
                    timer.Once(1f, () => Interface.Oxide.LoadAllPlugins());
                    yield break;
                }

                PrintWarning(installed == null
                    ? $"EZPZExtension {version} is installed. Restart the server to load it."
                    : $"EZPZExtension {version} is ready (running {installed.ToString(installed.Revision > 0 ? 4 : 3)}). Restart the server to use it.");
            }
        }

        private bool LoadNow()
        {
            try
            {
                // A full path, because Oxide's LoadExtension looks only in its own folder when given a bare name.
                return Interface.Oxide.LoadExtension(Path.Combine(ExtensionFolder, FileName)) && Interface.Oxide.GetExtension("EZPZ") != null;
            }
            catch (Exception ex)
            {
                PrintWarning($"EZPZExtension couldn't load without a restart ({ex.Message}).");
                return false;
            }
        }

        private static System.Version InstalledVersion(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                // The file's version stamp, read without opening it as an assembly (that prints a loader line on some hosts).
                string stamp = System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileVersion;
                return TryParse(stamp, out System.Version version) ? version : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool TryParse(string text, out System.Version version)
        {
            version = null;
            if (string.IsNullOrEmpty(text) || !System.Version.TryParse(text.TrimStart('v', 'V'), out System.Version parsed)) return false;
            version = new System.Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build), Math.Max(0, parsed.Revision));
            return true;
        }

        private static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
