// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System.Collections.Generic;
using System.Text;

namespace EZPZ.UI
{
    // A window built once with %TOKENS% in its text, filled in per player without building it again.
    // Tokens are letters, digits and _ between two % signs, such as %NAME% or %HP_LEFT%. Values are
    // escaped for JSON as they go in, so any text is safe. A token with no value is left as written.
    //
    //   static EzTemplate _card = EzTemplate.From(cardWindow);   // once
    //   EzUI.Send(player, _card.Fill("NAME", player.displayName, "KILLS", kills.ToString()));
    public sealed class EzTemplate
    {
        // Literal text and token names, alternating: even entries are text, odd entries are tokens.
        private readonly string[] _parts;
        private readonly int _length;

        private EzTemplate(List<string> parts, int length)
        {
            _parts = parts.ToArray();
            _length = length;
        }

        public static EzTemplate From(BaseContainer window) => From(EzUI.ToJson(window));

        public static EzTemplate From(string json)
        {
            List<string> parts = new List<string>();
            json ??= string.Empty;
            int start = 0, i = 0;
            while (i < json.Length)
            {
                if (json[i] == '%')
                {
                    int end = i + 1;
                    while (end < json.Length && IsTokenChar(json[end])) end++;
                    if (end > i + 1 && end < json.Length && json[end] == '%')
                    {
                        parts.Add(json.Substring(start, i - start));
                        parts.Add(json.Substring(i + 1, end - i - 1));
                        start = i = end + 1;
                        continue;
                    }
                }
                i++;
            }
            parts.Add(json.Substring(start));
            return new EzTemplate(parts, json.Length);
        }

        // The token names this template holds, in order.
        public IEnumerable<string> Tokens
        {
            get
            {
                for (int i = 1; i < _parts.Length; i += 2) yield return _parts[i];
            }
        }

        // Fills tokens from name and value pairs: Fill("NAME", "Bob", "HP", "100").
        public string Fill(params string[] pairs)
        {
            if (pairs == null || pairs.Length < 2) return Fill((IDictionary<string, string>)null);
            Dictionary<string, string> values = new Dictionary<string, string>(pairs.Length / 2);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                if (pairs[i] != null) values[pairs[i]] = pairs[i + 1];
            return Fill(values);
        }

        public string Fill(IDictionary<string, string> values)
        {
            StringBuilder sb = new StringBuilder(_length + 64);
            for (int i = 0; i < _parts.Length; i++)
            {
                if (i % 2 == 0) { sb.Append(_parts[i]); continue; }
                if (values != null && values.TryGetValue(_parts[i], out string value)) Json.AppendEscaped(sb, value);
                else sb.Append('%').Append(_parts[i]).Append('%');
            }
            return sb.ToString();
        }

        private static bool IsTokenChar(char c) => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '_';
    }
}
