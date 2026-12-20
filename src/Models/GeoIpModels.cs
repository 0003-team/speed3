using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace SpeedThree
{
    public class GeoIpResult
    {
        public string Ip = "";
        public string IpVersion = "IPv4";
        public string Country = "Unknown";
        public string CountryCode = "";
        public string Region = "";
        public string City = "";
        public string Postal = "";
        public string Lat = "";
        public string Lon = "";
        public string Timezone = "";
        public string Isp = "";
        public string Org = "";
        public string Asn = "";
        public bool IsVpnOrHosting = false;
        public string ActiveAdapter = "";
        public string LocalIp = "";
        public DateTime Timestamp = DateTime.Now;
        public bool Success = false;
        public string ErrorMessage = "";
    }

    public static class SimpleJsonHelper
    {
        public static Dictionary<string, object> ParseObject(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                int pos = 0;
                object parsed = ParseValue(json, ref pos);
                return parsed as Dictionary<string, object>;
            }
            catch
            {
                return null;
            }
        }

        public static string Extract(string json, string key)
        {
            Dictionary<string, object> root = ParseObject(json);
            if (root == null) return "";
            return GetString(root, key);
        }

        public static string GetString(Dictionary<string, object> obj, params string[] keys)
        {
            if (obj == null || keys == null) return "";
            for (int i = 0; i < keys.Length; i++)
            {
                string val = GetValueByPath(obj, keys[i]);
                if (!string.IsNullOrEmpty(val)) return val;
            }
            return "";
        }

        public static bool? GetBool(Dictionary<string, object> obj, string path)
        {
            object raw = GetRawByPath(obj, path);
            if (raw is bool) return (bool)raw;
            if (raw is string)
            {
                bool b;
                if (bool.TryParse((string)raw, out b)) return b;
            }
            return null;
        }

        private static object GetRawByPath(Dictionary<string, object> obj, string path)
        {
            if (obj == null || string.IsNullOrEmpty(path)) return null;
            string[] segments = path.Split('.');
            object current = obj;
            for (int i = 0; i < segments.Length; i++)
            {
                Dictionary<string, object> dict = current as Dictionary<string, object>;
                if (dict == null) return null;

                object next;
                if (!TryGetIgnoreCase(dict, segments[i], out next)) return null;
                current = next;
            }
            return current;
        }

        private static string GetValueByPath(Dictionary<string, object> obj, string path)
        {
            object val = GetRawByPath(obj, path);
            if (val == null) return "";

            if (val is string) return ((string)val).Trim();
            if (val is bool) return ((bool)val) ? "true" : "false";
            if (val is double) return ((double)val).ToString(CultureInfo.InvariantCulture);
            if (val is long) return ((long)val).ToString(CultureInfo.InvariantCulture);

            List<object> list = val as List<object>;
            if (list != null && list.Count > 0 && list[0] != null)
            {
                if (list[0] is string) return ((string)list[0]).Trim();
                if (list[0] is double) return ((double)list[0]).ToString(CultureInfo.InvariantCulture);
                if (list[0] is long) return ((long)list[0]).ToString(CultureInfo.InvariantCulture);
            }

            return "";
        }

        private static bool TryGetIgnoreCase(Dictionary<string, object> dict, string key, out object value)
        {
            if (dict.TryGetValue(key, out value)) return true;
            foreach (KeyValuePair<string, object> kv in dict)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    value = kv.Value;
                    return true;
                }
            }
            value = null;
            return false;
        }

        private static void SkipWhitespace(string json, ref int pos)
        {
            while (pos < json.Length && char.IsWhiteSpace(json[pos])) pos++;
        }

        private static object ParseValue(string json, ref int pos)
        {
            SkipWhitespace(json, ref pos);
            if (pos >= json.Length) return null;

            char c = json[pos];
            if (c == '{') return ParseObjectInternal(json, ref pos);
            if (c == '[') return ParseArrayInternal(json, ref pos);
            if (c == '"') return ParseStringInternal(json, ref pos);
            if (c == 't' || c == 'f') return ParseBoolInternal(json, ref pos);
            if (c == 'n') { ParseNullInternal(json, ref pos); return null; }
            if (c == '-' || (c >= '0' && c <= '9')) return ParseNumberInternal(json, ref pos);
            throw new FormatException("Unexpected JSON token at " + pos);
        }

        private static Dictionary<string, object> ParseObjectInternal(string json, ref int pos)
        {
            Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            pos++; // '{'
            SkipWhitespace(json, ref pos);
            if (pos < json.Length && json[pos] == '}')
            {
                pos++;
                return dict;
            }

            while (pos < json.Length)
            {
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length || json[pos] != '"') break;

                string key = ParseStringInternal(json, ref pos);
                SkipWhitespace(json, ref pos);
                if (pos >= json.Length || json[pos] != ':') break;
                pos++; // ':'

                object val = ParseValue(json, ref pos);
                dict[key] = val;

                SkipWhitespace(json, ref pos);
                if (pos < json.Length && json[pos] == ',')
                {
                    pos++;
                    continue;
                }
                if (pos < json.Length && json[pos] == '}')
                {
                    pos++;
                    break;
                }
                break;
            }
            return dict;
        }

        private static List<object> ParseArrayInternal(string json, ref int pos)
        {
            List<object> list = new List<object>();
            pos++; // '['
            SkipWhitespace(json, ref pos);
            if (pos < json.Length && json[pos] == ']')
            {
                pos++;
                return list;
            }

            while (pos < json.Length)
            {
                object val = ParseValue(json, ref pos);
                list.Add(val);

                SkipWhitespace(json, ref pos);
                if (pos < json.Length && json[pos] == ',')
                {
                    pos++;
                    continue;
                }
                if (pos < json.Length && json[pos] == ']')
                {
                    pos++;
                    break;
                }
                break;
            }
            return list;
        }

        private static string ParseStringInternal(string json, ref int pos)
        {
            pos++; // opening '"'
            StringBuilder sb = new StringBuilder();
            while (pos < json.Length)
            {
                char c = json[pos++];
                if (c == '"') return sb.ToString();
                if (c == '\\' && pos < json.Length)
                {
                    char esc = json[pos++];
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
                            if (pos + 4 <= json.Length)
                            {
                                string hex = json.Substring(pos, 4);
                                int code;
                                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                {
                                    sb.Append((char)code);
                                }
                                pos += 4;
                            }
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
            return sb.ToString();
        }

        private static bool ParseBoolInternal(string json, ref int pos)
        {
            if (string.Compare(json, pos, "true", 0, 4, StringComparison.OrdinalIgnoreCase) == 0)
            {
                pos += 4;
                return true;
            }
            if (string.Compare(json, pos, "false", 0, 5, StringComparison.OrdinalIgnoreCase) == 0)
            {
                pos += 5;
                return false;
            }
            throw new FormatException("Invalid boolean at " + pos);
        }

        private static void ParseNullInternal(string json, ref int pos)
        {
            if (string.Compare(json, pos, "null", 0, 4, StringComparison.OrdinalIgnoreCase) == 0)
            {
                pos += 4;
                return;
            }
            throw new FormatException("Invalid null at " + pos);
        }

        private static object ParseNumberInternal(string json, ref int pos)
        {
            int start = pos;
            while (pos < json.Length)
            {
                char c = json[pos];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E')
                {
                    pos++;
                }
                else
                {
                    break;
                }
            }
            string numStr = json.Substring(start, pos - start);
            long lVal;
            if (!numStr.Contains(".") && !numStr.Contains("e") && !numStr.Contains("E") &&
                long.TryParse(numStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out lVal))
            {
                return lVal;
            }
            double dVal;
            if (double.TryParse(numStr, NumberStyles.Float, CultureInfo.InvariantCulture, out dVal))
            {
                return dVal;
            }
            return numStr;
        }

        public static string GetFlagEmoji(string countryCode)
        {
            if (string.IsNullOrEmpty(countryCode) || countryCode.Length != 2) return "🌐";
            countryCode = countryCode.ToUpperInvariant();
            try
            {
                int firstChar = 0x1F1E6 + (countryCode[0] - 'A');
                int secondChar = 0x1F1E6 + (countryCode[1] - 'A');
                return char.ConvertFromUtf32(firstChar) + char.ConvertFromUtf32(secondChar);
            }
            catch
            {
                return "🌐";
            }
        }
    }

    public class TimeoutWebClient : WebClient
    {
        public int TimeoutMs { get; set; }
        public TimeoutWebClient(int timeoutMs = 4500)
        {
            TimeoutMs = timeoutMs;
        }
        protected override WebRequest GetWebRequest(Uri uri)
        {
            WebRequest w = base.GetWebRequest(uri);
            w.Timeout = TimeoutMs;
            return w;
        }
    }
}
