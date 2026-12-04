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
    [Info("EZPZExtensionUpdater", "Mississipiensis", "1.0.2")]
    [Description("Keeps Oxide.Ext.EZPZ.dll up to date. Downloads new releases, checks them, and asks for a restart.")]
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

        // Checks once at boot. An update to a running copy only loads on a restart anyway; ezpz.update checks any time.
        private void OnServerInitialized() => Check();

        [Command("ezpz.update")]
        private void CmdUpdate(Core.Libraries.Covalence.IPlayer player, string command, string[] args)
        {
            if (!player.IsServer && !player.IsAdmin) return;
            Check(player);
        }

        private static bool IsFerrite => File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? ".", "ferrite-server.dll"))
            || AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "ferrite-server");

        // Where extensions load from: oxide/.oxide on Ferrite, RustDedicated_Data/Managed on Unity.
        private static string ExtensionFolder => IsFerrite
            ? Path.Combine(Interface.Oxide.RootDirectory, "oxide", ".oxide")
            : Path.Combine(Interface.Oxide.RootDirectory, "RustDedicated_Data", "Managed");

        private void Check() => Check(null);

        private void Check(Core.Libraries.Covalence.IPlayer caller)
        {
            if (_busy) return;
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
            System.Version installed = InstalledVersion(target);
            if (installed != null && installed >= latest)
            {
                if (caller != null) caller.Reply($"EZPZExtension {installed} is up to date.");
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
                try
                {
                    File.WriteAllBytes(temp, data);
                    if (File.Exists(target))
                    {
                        string old = target + ".old";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(target, old);
                    }
                    File.Move(temp, target);
                }
                catch (Exception ex)
                {
                    PrintWarning($"EZPZExtension {version} was downloaded but couldn't be put in place ({ex.Message}). It is saved as {temp}; rename it to {FileName} while the server is stopped.");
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
                    : $"EZPZExtension {version} is ready (running {installed}). Restart the server to use it.");
            }
        }

        private bool LoadNow()
        {
            try
            {
                return Interface.Oxide.LoadExtension(Path.GetFileNameWithoutExtension(FileName)) && Interface.Oxide.GetExtension("EZPZ") != null;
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
                return System.Reflection.AssemblyName.GetAssemblyName(path).Version;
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
