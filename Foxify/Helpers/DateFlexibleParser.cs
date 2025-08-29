using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Foxify.Models;

namespace Foxify.Helpers
{
    public static class DateFlexibleParser
    {
        // Coba parse sesuai daftar format input (jika diberikan via DateFormats)
        public static bool TryParseByFormats(string input, string formatsRaw, out DateTime dt)
        {
            dt = default(DateTime);
            if (string.IsNullOrWhiteSpace(formatsRaw)) return false;

            var parts = formatsRaw.Split(new[] { ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                var fmt = parts[i].Trim();
                if (fmt.Length == 0) continue;
                if (DateTime.TryParseExact(input, fmt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt))
                    return true;
            }
            return false;
        }

        // Auto detect YMD / DMY / MDY via regex angka + validasi rentang
        public static bool TryParseAuto(string input, string dateOrder, out DateTime dt)
        {
            dt = default(DateTime);
            if (string.IsNullOrWhiteSpace(input)) return false;

            // Y-M-D (Year first)
            if (dateOrder == "YMD" || dateOrder == "Auto")
            {
                var m = Regex.Match(input, @"(?<!\d)(?<Y>\d{4})\D(?<M>\d{1,2})\D(?<D>\d{1,2})(?:\D(?<h>\d{1,2}))?(?::(?<m>\d{1,2}))?(?::(?<s>\d{1,2}))?(?:\D(?<fff>\d{1,3}))?");
                if (m.Success && TryBuild(m, "Y", "M", "D", out dt)) return true;
            }
            // D-M-Y
            if (dateOrder == "DMY" || dateOrder == "Auto")
            {
                var m = Regex.Match(input, @"(?<!\d)(?<D>\d{1,2})\D(?<M>\d{1,2})\D(?<Y>\d{4})(?:\D(?<h>\d{1,2}))?(?::(?<m>\d{1,2}))?(?::(?<s>\d{1,2}))?(?:\D(?<fff>\d{1,3}))?");
                if (m.Success && TryBuild(m, "Y", "M", "D", out dt)) return true;
            }
            // M-D-Y
            if (dateOrder == "MDY" || dateOrder == "Auto")
            {
                var m = Regex.Match(input, @"(?<!\d)(?<M>\d{1,2})\D(?<D>\d{1,2})\D(?<Y>\d{4})(?:\D(?<h>\d{1,2}))?(?::(?<m>\d{1,2}))?(?::(?<s>\d{1,2}))?(?:\D(?<fff>\d{1,3}))?");
                if (m.Success && TryBuild(m, "Y", "M", "D", out dt)) return true;
            }

            return false;
        }

        private static bool TryBuild(Match m, string y, string mo, string d, out DateTime dt)
        {
            dt = default(DateTime);
            int Y = GetInt(m, y), M = GetInt(m, mo), D = GetInt(m, d);
            int hh = GetInt(m, "h"), mm = GetInt(m, "m"), ss = GetInt(m, "s"), fff = GetInt(m, "fff");

            if (Y < 1 || M < 1 || M > 12 || D < 1 || D > 31) return false;
            if (hh < 0 || hh > 23 || mm < 0 || mm > 59 || ss < 0 || ss > 59) return false;
            if (fff < 0 || fff > 999) fff = 0;

            try
            {
                dt = new DateTime(Y, M, D, Math.Max(0, hh), Math.Max(0, mm), Math.Max(0, ss), fff);
                return true;
            }
            catch { return false; }
        }

        private static int GetInt(Match m, string group)
        {
            Group g = m.Groups[group];
            if (g == null || !g.Success) return -1;
            int v; return int.TryParse(g.Value, out v) ? v : -1;
        }

        public static bool TryParseFlexible(string cleanedInput, MergeOptions opt, out DateTime dt)
        {
            dt = default(DateTime);
            // 1) jika DateFormats diisi, gunakan itu (mendahului)
            if (TryParseByFormats(cleanedInput, opt.DateFormatsRaw, out dt)) return true;

            // 2) jika DateFormat tunggal diisi, coba exact
            if (!string.IsNullOrWhiteSpace(opt.DateFormat))
            {
                DateTime tmp;
                if (DateTime.TryParseExact(cleanedInput, opt.DateFormat.Trim(), CultureInfo.InvariantCulture,
                                           DateTimeStyles.AssumeLocal, out tmp))
                {
                    dt = tmp; return true;
                }
            }

            // 3) Auto detect berdasarkan DateOrder (Auto/YMD/DMY/MDY)
            string order = string.IsNullOrWhiteSpace(opt.DateOrder) ? "Auto" : opt.DateOrder.Trim();
            if (TryParseAuto(cleanedInput, order, out dt)) return true;

            // 4) Fallback terakhir
            return DateTime.TryParse(cleanedInput, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt)
                || DateTime.TryParse(cleanedInput, out dt);
        }
    }
}
