// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System.Reflection;
using Oxide.Core;
using Oxide.Core.Extensions;

namespace EZPZ
{
    // The Oxide entry point. Oxide loads any Oxide.Ext.*.dll it finds next to the game (or in its
    // extensions folder), and plugins can then use the EZPZ namespaces without a // Reference line.
    public class EzpzExtension : Extension
    {
        private static readonly VersionNumber AssemblyVersion = ReadVersion();

        public EzpzExtension(ExtensionManager manager) : base(manager) { }

        public override string Name => "EZPZ";
        public override string Author => "Mississipiensis";
        public override VersionNumber Version => AssemblyVersion;
        public override bool SupportsReloading => false;

        public override void Load()
        {
            Start();
            // Its own small plugin, for the ezpz.ui console command. Hosts without plugin loaders skip it.
            try { Manager.RegisterPluginLoader(new UI.EzpzPluginLoader()); }
            catch (System.Exception ex) { Interface.Oxide?.LogWarning($"[EZPZ] The ezpz.ui command is off on this host: {ex.Message}"); }
        }

        private static bool _started;

        internal static void Start()
        {
            if (_started) return;
            _started = true;
            UI.MainThread.Capture();
            Interface.Oxide?.LogInfo($"EZPZExtension {AssemblyVersion} by Mississipiensis loaded ({Engine}).");
        }

        public override void OnModLoad() { }

#if FERRITE
        public const string Engine = "Ferrite";
#else
        public const string Engine = "Unity";
#endif

        private static VersionNumber ReadVersion()
        {
            System.Version v = typeof(EzpzExtension).Assembly.GetName().Version;
            return new VersionNumber(v.Major, v.Minor, v.Build);
        }
    }

#if CARBON
    // Carbon on Ferrite no longer turns an Oxide extension into one of its own, so it gets this entry point.
    // Only the Ferrite Carbon build has it, so the Oxide builds carry no Carbon reference.
    internal sealed class CarbonEntry : Carbon.ICarbonExtension
    {
        public void Awake(System.EventArgs args) { }
        public void OnLoaded(System.EventArgs args) => EzpzExtension.Start();
        public void OnUnloaded(System.EventArgs args) { }
    }
#endif
}
