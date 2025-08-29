using System;

namespace Foxify.Helpers
{
    public static class CsvEscape
    {
        public static string Escape(string s)
        {
            if (s == null) s = "";
            bool needQuote = s.IndexOfAny(new char[] { ',', '"', '\n', '\r' }) >= 0;
            s = s.Replace("\"", "\"\"");
            return needQuote ? "\"" + s + "\"" : s;
        }
    }
}
