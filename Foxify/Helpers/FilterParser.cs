using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Foxify.Models;

namespace Foxify.Helpers
{
    public static class FilterParser
    {
        private static readonly Regex RuleRegex = new Regex(@"^\s*(\d+)\s*=\s*""(.*)""\s*$", RegexOptions.Compiled);

        public static List<FilterRule> Parse(string filtersRaw, string modeDefault)
        {
            var list = new List<FilterRule>();
            if (string.IsNullOrWhiteSpace(filtersRaw)) return list;

            var parts = filtersRaw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                var m = RuleRegex.Match(p);
                if (!m.Success) continue;
                int idx;
                if (!int.TryParse(m.Groups[1].Value, out idx)) continue;
                string val = m.Groups[2].Value ?? "";
                var r = new FilterRule
                {
                    ColumnIndex = idx,
                    Mode = string.IsNullOrEmpty(modeDefault) ? "exact" : modeDefault.ToLowerInvariant(),
                    Value = val
                };
                list.Add(r);
            }
            return list;
        }

        public static bool MatchAll(System.Collections.Generic.List<FilterRule> rules, string[] row)
        {
            if (rules == null || rules.Count == 0) return true;
            for (int i = 0; i < rules.Count; i++)
            {
                var r = rules[i];
                string cell = r.ColumnIndex >= 0 && r.ColumnIndex < row.Length ? (row[r.ColumnIndex] ?? "") : "";
                if (!MatchOne(r, cell)) return false;
            }
            return true;
        }

        private static bool MatchOne(FilterRule r, string cell)
        {
            var v = r.Value ?? "";
            var c = cell ?? "";
            switch ((r.Mode ?? "exact").ToLowerInvariant())
            {
                case "exact": return string.Equals(c, v, StringComparison.OrdinalIgnoreCase);
                case "contains": return c.IndexOf(v, StringComparison.OrdinalIgnoreCase) >= 0;
                case "startswith": return c.StartsWith(v, StringComparison.OrdinalIgnoreCase);
                default: return string.Equals(c, v, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
