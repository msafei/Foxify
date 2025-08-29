using System;
using System.Globalization;
using System.Text;

namespace Foxify.Helpers
{
    public static class DateNormalizer
    {
        public static string Clean(string raw)
        {
            if (raw == null) return "";
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '[' || c == ']' || c == '{' || c == '}' || c == '\'') continue;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        public static bool TryNormalize(string raw, string targetFormat, out string normalized)
        {
            normalized = "";
            string s = Clean(raw);
            if (s.Length == 0) return false;

            DateTime dt;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt) ||
                DateTime.TryParse(s, out dt))
            {
                normalized = dt.ToString(targetFormat, CultureInfo.InvariantCulture);
                return true;
            }
            return false;
        }
    }
}
