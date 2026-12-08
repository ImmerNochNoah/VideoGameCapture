using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>
/// Lightweight, zero-dependency JSON parser and pretty-printer for flat string-to-string
/// localization files (e.g. languages/en.json, languages/de.json).
/// Unity's JsonUtility cannot serialize Dictionary&lt;string, string&gt;, so this utility
/// provides standard, human-editable JSON support without requiring Newtonsoft.Json.
/// </summary>
public static class LanguageJsonUtility
{
    public static List<KeyValuePair<string, string>> ParseOrdered(string json)
    {
        var result = new List<KeyValuePair<string, string>>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        int i = 0;
        int len = json.Length;

        // Skip UTF-8 BOM if a user editor saved one
        if (len > 0 && json[0] == '\uFEFF')
        {
            i = 1;
        }

        SkipWhitespace(json, ref i);
        if (i >= len || json[i] != '{')
        {
            throw new FormatException("Language JSON must start with '{'.");
        }
        i++; // consume '{'

        var seenKeys = new Dictionary<string, int>(StringComparer.Ordinal);

        while (i < len)
        {
            SkipWhitespace(json, ref i);
            if (i >= len)
            {
                throw new FormatException("Unexpected end of JSON object.");
            }

            if (json[i] == '}')
            {
                return result;
            }

            string key = ReadString(json, ref i);

            SkipWhitespace(json, ref i);
            if (i >= len || json[i] != ':')
            {
                throw new FormatException($"Expected ':' after key '{key}' at index {i}.");
            }
            i++; // consume ':'

            SkipWhitespace(json, ref i);
            string value = ReadString(json, ref i);

            if (seenKeys.TryGetValue(key, out int existingIdx))
            {
                result[existingIdx] = new KeyValuePair<string, string>(key, value);
            }
            else
            {
                seenKeys[key] = result.Count;
                result.Add(new KeyValuePair<string, string>(key, value));
            }

            SkipWhitespace(json, ref i);
            if (i >= len)
            {
                throw new FormatException("Unexpected end of JSON object after value.");
            }

            if (json[i] == ',')
            {
                i++; // consume ','
                // Tolerate trailing comma before '}'
                SkipWhitespace(json, ref i);
                if (i < len && json[i] == '}')
                {
                    return result;
                }
            }
            else if (json[i] == '}')
            {
                return result;
            }
            else
            {
                throw new FormatException($"Expected ',' or '}}' at index {i}, found '{json[i]}'.");
            }
        }

        throw new FormatException("Unterminated JSON object.");
    }

    public static string SerializeOrdered(IReadOnlyList<KeyValuePair<string, string>> entries)
    {
        var sb = new StringBuilder(4096);
        sb.Append("{\n");

        if (entries != null)
        {
            for (int idx = 0; idx < entries.Count; idx++)
            {
                KeyValuePair<string, string> kvp = entries[idx];
                sb.Append("  \"");
                AppendEscaped(sb, kvp.Key ?? string.Empty);
                sb.Append("\": \"");
                AppendEscaped(sb, kvp.Value ?? string.Empty);
                sb.Append('"');

                if (idx < entries.Count - 1)
                {
                    sb.Append(',');
                }
                sb.Append('\n');
            }
        }

        sb.Append("}\n");
        return sb.ToString();
    }

    private static void SkipWhitespace(string s, ref int i)
    {
        while (i < s.Length)
        {
            char c = s[i];
            if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
            {
                i++;
            }
            else
            {
                break;
            }
        }
    }

    private static string ReadString(string s, ref int i)
    {
        if (i >= s.Length || s[i] != '"')
        {
            throw new FormatException($"Expected '\"' at index {i}.");
        }
        i++; // consume opening '"'

        var sb = new StringBuilder();
        while (i < s.Length)
        {
            char c = s[i++];
            if (c == '"')
            {
                return sb.ToString();
            }

            if (c == '\\')
            {
                if (i >= s.Length)
                {
                    throw new FormatException("Unterminated escape sequence in JSON string.");
                }

                char esc = s[i++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length)
                        {
                            throw new FormatException("Invalid unicode escape sequence in JSON string.");
                        }
                        string hex = s.Substring(i, 4);
                        if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort codeUnit))
                        {
                            throw new FormatException($"Invalid hex unicode escape '\\u{hex}'.");
                        }
                        sb.Append((char)codeUnit);
                        i += 4;
                        break;
                    default:
                        sb.Append(esc);
                        break;
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        throw new FormatException("Unterminated JSON string.");
    }

    private static void AppendEscaped(StringBuilder sb, string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                    {
                        sb.Append("\\u");
                        sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }
    }
}
