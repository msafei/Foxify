using System.Collections.Generic;
using System.Text;

namespace Foxify.Helpers
{
    public static class SymbolCleaner
    {
        public static void CleanRow(string[] row, string symbolChars)
        {
            if (row == null || string.IsNullOrEmpty(symbolChars)) return;

            var removeSet = new HashSet<char>(symbolChars);
            for (int i = 0; i < row.Length; i++)
            {
                var s = row[i];
                if (string.IsNullOrEmpty(s)) continue;

                var sb = new StringBuilder(s.Length);
                for (int j = 0; j < s.Length; j++)
                {
                    char c = s[j];
                    if (!removeSet.Contains(c)) sb.Append(c);
                }
                row[i] = sb.ToString();
            }
        }
    }
}
