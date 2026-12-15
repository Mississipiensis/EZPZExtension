// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace EZPZ.UI
{
    // Small hand written JSON writer for CUI payloads. It writes straight into one reused
    // StringBuilder, so building a window costs one string at the end and nothing per element.
    internal sealed class Json
    {
        [System.ThreadStatic] private static Json _spare;

        private readonly StringBuilder _sb = new StringBuilder(4096);
        private bool _first;

        public static Json Rent()
        {
            Json json = _spare ?? new Json();
            _spare = null;
            json._sb.Clear();
            json._first = true;
            json.Scale = 1f;
            return json;
        }

        // Offsets and font sizes are multiplied by this while writing (see EzScale); 1 leaves them as built.
        internal float Scale = 1f;

        public string ToStringAndReturn()
        {
            string result = _sb.ToString();
            if (_sb.Capacity <= 1 << 20) _spare = this;
            return result;
        }

        public void BeginArray() { Comma(); _sb.Append('['); _first = true; }
        public void EndArray() { _sb.Append(']'); _first = false; }
        public void BeginObject() { Comma(); _sb.Append('{'); _first = true; }
        public void EndObject() { _sb.Append('}'); _first = false; }

        public void Key(string name)
        {
            Comma();
            _sb.Append('"').Append(name).Append("\":");
            _first = true;
        }

        public void BeginArray(string name) { Key(name); _sb.Append('['); _first = true; }

        public void Prop(string name, string value)
        {
            Key(name);
            String(value);
            _first = false;
        }

        // Writes a value that is already known to need no escaping.
        public void PropRaw(string name, string value)
        {
            Key(name);
            _sb.Append('"').Append(value).Append('"');
            _first = false;
        }

        public void Prop(string name, int value)
        {
            Key(name);
            AppendInt(_sb, value);
            _first = false;
        }

        public void Prop(string name, ulong value)
        {
            Key(name);
            AppendUInt(_sb, value);
            _first = false;
        }

        public void Prop(string name, float value)
        {
            Key(name);
            AppendFloat(_sb, value);
            _first = false;
        }

        public void Prop(string name, bool value)
        {
            Key(name);
            _sb.Append(value ? "true" : "false");
            _first = false;
        }

        public void PropColor(string name, Color c)
        {
            Key(name);
            _sb.Append('"');
            AppendFloat(_sb, c.R).Append(' ');
            AppendFloat(_sb, c.G).Append(' ');
            AppendFloat(_sb, c.B).Append(' ');
            AppendFloat(_sb, c.A);
            _sb.Append('"');
            _first = false;
        }

        public void PropVector(string name, float x, float y)
        {
            Key(name);
            _sb.Append('"');
            AppendFloat(_sb, x).Append(' ');
            AppendFloat(_sb, y);
            _sb.Append('"');
            _first = false;
        }

        private void Comma()
        {
            if (!_first) _sb.Append(',');
            _first = false;
        }

        private void String(string s)
        {
            _sb.Append('"');
            AppendEscaped(_sb, s);
            _sb.Append('"');
        }

        // Writes s as the inside of a JSON string, the way every text field is written.
        internal static void AppendEscaped(StringBuilder sb, string s)
        {
            if (s != null)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\':
                            // Text from lang and config files often holds escapes as two characters,
                            // like \n for a line break. Line breaks and tabs become the real character
                            // (see below), other valid escapes pass through as written, and any other
                            // backslash is sent as a backslash.
                            int length = EscapeLength(s, i);
                            if (length == 2 && (s[i + 1] == 'n' || s[i + 1] == 'r' || s[i + 1] == 't'))
                            {
                                sb.Append(s[i + 1] == 'n' ? '\n' : s[i + 1] == 'r' ? '\r' : '\t');
                                i++;
                            }
                            else if (length == 6 && Unescaped(s, i) is char u && u >= ' ' && u != '"' && u != '\\'
                                     && !char.IsSurrogate(u) && u != (char)0x85 && u != (char)0x2028 && u != (char)0x2029)
                            {
                                sb.Append(u);
                                i += 5;
                            }
                            else if (length > 0)
                            {
                                sb.Append(s, i, length);
                                i += length - 1;
                            }
                            else
                            {
                                sb.Append("\\\\");
                            }
                            break;
                        // The Ferrite client shows a \n escape as the two characters, so line breaks
                        // and tabs are sent as the real character, which both engines' clients read.
                        case '\n':
                        case '\r':
                        case '\t':
                            sb.Append(c);
                            break;
                        case '\b': sb.Append("\\b"); break;
                        case '\f': sb.Append("\\f"); break;
                        default:
                            if (c < ' ' || c == '\u0085' || c == '\u2028' || c == '\u2029')
                                sb.Append("\\u").Append(((int)c).ToString("x4"));
                            else
                                sb.Append(c);
                            break;
                    }
                }
            }
        }

        // The length of a valid JSON escape starting at a backslash (2, or 6 for \uXXXX), or 0.
        private static int EscapeLength(string s, int i)
        {
            if (i + 1 >= s.Length) return 0;
            switch (s[i + 1])
            {
                case 'n': case 't': case 'r': case 'b': case 'f': case '"': case '\\': case '/':
                    return 2;
                case 'u':
                    if (i + 5 >= s.Length) return 0;
                    for (int k = i + 2; k < i + 6; k++)
                        if (!Uri.IsHexDigit(s[k])) return 0;
                    return 6;
                default:
                    return 0;
            }
        }

        // The character a \uXXXX escape at i stands for; EscapeLength has checked the digits.
        private static char Unescaped(string s, int i)
            => (char)int.Parse(s.AsSpan(i + 2, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        // Seven significant digits, the precision the game itself prints floats with, so both
        // engines produce the same text. Negative zero prints as 0.
        internal static StringBuilder AppendFloat(StringBuilder sb, float value)
        {
            // NaN and infinity aren't JSON; the client would drop the whole message.
            if (value == 0f || float.IsNaN(value) || float.IsInfinity(value)) return sb.Append('0');
            int whole = (int)value;
            if (whole == value && whole > -1000000 && whole < 1000000) return AppendInt(sb, whole);
            // Windows repeat the same few hundred values (offsets, colors), so each thread keeps the
            // text it already made instead of formatting, and allocating, again.
            Dictionary<int, string> cache = _floatText ??= new Dictionary<int, string>(512);
            int bits = BitConverter.SingleToInt32Bits(value);
            if (!cache.TryGetValue(bits, out string text))
            {
                if (cache.Count >= 8192) cache.Clear();
                cache[bits] = text = value.ToString("G7", CultureInfo.InvariantCulture);
            }
            return sb.Append(text);
        }

        [ThreadStatic] private static Dictionary<int, string> _floatText;

        // Writes the digits straight into the builder, with no string in between.
        internal static StringBuilder AppendInt(StringBuilder sb, long value)
        {
            if (value < 0)
            {
                if (value == long.MinValue) return sb.Append("-9223372036854775808");
                sb.Append('-');
                value = -value;
            }
            return AppendUInt(sb, (ulong)value);
        }

        internal static StringBuilder AppendUInt(StringBuilder sb, ulong value)
        {
            if (value < 10) return sb.Append((char)('0' + value));
            int start = sb.Length;
            while (value > 0)
            {
                sb.Append((char)('0' + value % 10));
                value /= 10;
            }
            // The digits went in backwards; turn them around.
            for (int i = start, j = sb.Length - 1; i < j; i++, j--)
            {
                char c = sb[i];
                sb[i] = sb[j];
                sb[j] = c;
            }
            return sb;
        }

        internal static string Float(float value) => AppendFloat(new StringBuilder(12), value).ToString();

        internal static string Floats(float x, float y)
        {
            StringBuilder sb = new StringBuilder(24);
            AppendFloat(sb, x).Append(' ');
            AppendFloat(sb, y);
            return sb.ToString();
        }

        internal static string Floats(float r, float g, float b, float a)
        {
            StringBuilder sb = new StringBuilder(40);
            AppendFloat(sb, r).Append(' ');
            AppendFloat(sb, g).Append(' ');
            AppendFloat(sb, b).Append(' ');
            AppendFloat(sb, a);
            return sb.ToString();
        }
    }
}
