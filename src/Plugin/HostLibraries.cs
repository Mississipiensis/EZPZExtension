// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Oxide.Core;
using Oxide.Core.Libraries;
using Oxide.Core.Plugins;

namespace EZPZ
{
    // The lang and permission calls EzPlugin makes. Oxide hosts take them as written. Carbon on Ferrite
    // converts the extension, but its versions take a different owner type, so the direct call can't be
    // found there; those hosts get the same method looked up by name, with its optional parameters filled.
    internal static class HostLibraries
    {
        private static bool _byName;
        private static readonly Dictionary<string, Entry> Methods = new Dictionary<string, Entry>();

        // Fixed cache keys, so a call by name builds no strings. The four names are unique across both libraries.
        private const string RegisterMessagesKey = "Lang.RegisterMessages/2";
        private const string GetMessageKey = "Lang.GetMessage/3";
        private const string PermissionExistsKey = "Permission.PermissionExists/2";
        private const string RegisterPermissionKey = "Permission.RegisterPermission/2";

        // A method found by name, the default values of its optional parameters, and whether the
        // "no method fits" error was already logged.
        private sealed class Entry
        {
            public MethodInfo Method;
            public object[] Defaults;
            public bool Logged;
        }

        private static Lang LangLibrary => Interface.Oxide.GetLibrary<Lang>();

        private static Permission PermissionLibrary => Interface.Oxide.GetLibrary<Permission>();

        internal static void RegisterMessages(Dictionary<string, string> messages, Plugin plugin)
        {
            if (!_byName)
            {
                try { RegisterMessagesDirect(messages, plugin); return; }
                catch (MissingMethodException) { _byName = true; }
            }
            ByName(LangLibrary, "RegisterMessages", RegisterMessagesKey, messages, plugin);
        }

        internal static string GetMessage(string key, Plugin plugin, string userId)
        {
            if (!_byName)
            {
                try { return GetMessageDirect(key, plugin, userId); }
                catch (MissingMethodException) { _byName = true; }
            }
            return ByName(LangLibrary, "GetMessage", GetMessageKey, key, plugin, userId) as string ?? key;
        }

        internal static bool PermissionExists(string name, Plugin plugin)
        {
            if (!_byName)
            {
                try { return PermissionExistsDirect(name, plugin); }
                catch (MissingMethodException) { _byName = true; }
            }
            return ByName(PermissionLibrary, "PermissionExists", PermissionExistsKey, name, plugin) is bool exists && exists;
        }

        internal static void RegisterPermission(string name, Plugin plugin)
        {
            if (!_byName)
            {
                try { RegisterPermissionDirect(name, plugin); return; }
                catch (MissingMethodException) { _byName = true; }
            }
            ByName(PermissionLibrary, "RegisterPermission", RegisterPermissionKey, name, plugin);
        }

        // Each direct call sits in its own method, so a missing method fails the call to it, where it is caught.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterMessagesDirect(Dictionary<string, string> messages, Plugin plugin) => LangLibrary.RegisterMessages(messages, plugin);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string GetMessageDirect(string key, Plugin plugin, string userId) => LangLibrary.GetMessage(key, plugin, userId);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool PermissionExistsDirect(string name, Plugin plugin) => PermissionLibrary.PermissionExists(name, plugin);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterPermissionDirect(string name, Plugin plugin) => PermissionLibrary.RegisterPermission(name, plugin);

        // Calls the library's public instance method with this name whose leading parameters take the
        // arguments given and whose remaining parameters are optional. The lookup runs once per key; later
        // calls reuse the method and its default values.
        private static object ByName(object library, string name, string cacheKey, params object[] args)
        {
            if (library == null) return null;
            Entry entry;
            bool logError = false;
            lock (Methods)
            {
                if (!Methods.TryGetValue(cacheKey, out entry))
                {
                    entry = new Entry();
                    foreach (MethodInfo candidate in library.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public))
                    {
                        if (candidate.Name != name) continue;
                        ParameterInfo[] parameters = candidate.GetParameters();
                        if (!Fits(parameters, args)) continue;
                        entry.Method = candidate;
                        entry.Defaults = new object[parameters.Length];
                        for (int i = 0; i < parameters.Length; i++) entry.Defaults[i] = parameters[i].DefaultValue;
                        break;
                    }
                    Methods[cacheKey] = entry;
                }
                if (entry.Method == null && !entry.Logged) { entry.Logged = true; logError = true; }
            }
            if (entry.Method == null)
            {
                if (logError) Interface.Oxide.LogError($"[EZPZExtension] This host's {library.GetType().Name} library has no {name} that fits, so the call was skipped.");
                return null;
            }
            // A fresh array each call, since the call can re-enter.
            object[] values = new object[entry.Defaults.Length];
            for (int i = 0; i < values.Length; i++) values[i] = i < args.Length ? args[i] : entry.Defaults[i];
            return entry.Method.Invoke(library, values);
        }

        private static bool Fits(ParameterInfo[] parameters, object[] args)
        {
            if (parameters.Length < args.Length) return false;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (i >= args.Length) { if (!parameters[i].IsOptional) return false; continue; }
                if (args[i] != null && !parameters[i].ParameterType.IsInstanceOfType(args[i])) return false;
            }
            return true;
        }
    }
}
