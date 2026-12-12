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
        private static readonly Dictionary<string, MethodInfo> Methods = new Dictionary<string, MethodInfo>();

        private static Lang LangLibrary => Interface.Oxide.GetLibrary<Lang>();

        private static Permission PermissionLibrary => Interface.Oxide.GetLibrary<Permission>();

        internal static void RegisterMessages(Dictionary<string, string> messages, Plugin plugin)
        {
            if (!_byName)
            {
                try { RegisterMessagesDirect(messages, plugin); return; }
                catch (MissingMethodException) { _byName = true; }
            }
            ByName(LangLibrary, "RegisterMessages", messages, plugin);
        }

        internal static string GetMessage(string key, Plugin plugin, string userId)
        {
            if (!_byName)
            {
                try { return GetMessageDirect(key, plugin, userId); }
                catch (MissingMethodException) { _byName = true; }
            }
            return ByName(LangLibrary, "GetMessage", key, plugin, userId) as string ?? key;
        }

        internal static bool PermissionExists(string name, Plugin plugin)
        {
            if (!_byName)
            {
                try { return PermissionExistsDirect(name, plugin); }
                catch (MissingMethodException) { _byName = true; }
            }
            return ByName(PermissionLibrary, "PermissionExists", name, plugin) is bool exists && exists;
        }

        internal static void RegisterPermission(string name, Plugin plugin)
        {
            if (!_byName)
            {
                try { RegisterPermissionDirect(name, plugin); return; }
                catch (MissingMethodException) { _byName = true; }
            }
            ByName(PermissionLibrary, "RegisterPermission", name, plugin);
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
        // arguments given and whose remaining parameters are optional.
        private static object ByName(object library, string name, params object[] args)
        {
            if (library == null) return null;
            Type type = library.GetType();
            string cacheKey = type.FullName + "." + name + "/" + args.Length;
            if (!Methods.TryGetValue(cacheKey, out MethodInfo method))
            {
                foreach (MethodInfo candidate in type.GetMethods(BindingFlags.Instance | BindingFlags.Public))
                    if (candidate.Name == name && Fits(candidate.GetParameters(), args)) { method = candidate; break; }
                Methods[cacheKey] = method;
            }
            if (method == null)
            {
                Interface.Oxide.LogError($"[EZPZExtension] This host's {type.Name} library has no {name} that fits, so the call was skipped.");
                return null;
            }
            ParameterInfo[] parameters = method.GetParameters();
            object[] values = new object[parameters.Length];
            for (int i = 0; i < values.Length; i++) values[i] = i < args.Length ? args[i] : parameters[i].DefaultValue;
            return method.Invoke(library, values);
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
