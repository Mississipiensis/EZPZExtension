// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System.Text;
using Oxide.Core;
using Oxide.Core.Libraries;

namespace EZPZ
{
    public static class PermissionEx
    {
        private static Permission _permission;
        private static Permission Lib => _permission ??= Interface.Oxide.GetLibrary<Permission>();

        public static bool HasPermission(this BasePlayer player, string perm) => player != null && Lib.UserHasPermission(player.UserIDString, perm);
        public static bool HasPermission(this ulong playerId, string perm) => Lib.UserHasPermission(playerId.ToString(), perm);
        public static bool HasPermission(this string playerId, string perm) => !string.IsNullOrEmpty(playerId) && Lib.UserHasPermission(playerId, perm);
    }

    public static class BasePlayerEx
    {
        // Sends one of the plugin's phrases to the player in their language.
        public static void LocalizedMessage(this BasePlayer player, EzPlugin plugin, string key)
        {
            if (player == null || plugin == null) return;
            player.ChatMessage(plugin.GetString(key, player));
        }

        public static void LocalizedMessage(this BasePlayer player, EzPlugin plugin, string key, params object[] args)
        {
            if (player == null || plugin == null) return;
            player.ChatMessage(plugin.FormatString(key, player, args));
        }
    }

    public static class StringEx
    {
        // Removes rich text tags such as <color=#fff> and </b>.
        public static string StripTags(this string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) return text;
            StringBuilder sb = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '<')
                {
                    int end = text.IndexOf('>', i + 1);
                    if (end > i && IsTag(text, i + 1, end))
                    {
                        i = end + 1;
                        continue;
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static readonly string[] Tags = { "b", "i", "u", "s", "color", "size", "material", "quad", "sup", "sub", "mark", "align", "font", "voffset", "line-height", "nobr", "lowercase", "uppercase", "smallcaps", "alpha", "cspace", "mspace", "indent", "margin", "pos", "rotate", "space", "sprite", "width", "link", "noparse", "style", "gradient" };

        private static bool IsTag(string text, int start, int end)
        {
            if (start < end && text[start] == '/') start++;
            int nameEnd = start;
            while (nameEnd < end && text[nameEnd] != '=' && text[nameEnd] != ' ') nameEnd++;
            int length = nameEnd - start;
            if (length <= 0) return false;
            foreach (string tag in Tags)
                if (tag.Length == length && string.CompareOrdinal(text, start, tag, 0, length) == 0) return true;
            return false;
        }
    }
}
