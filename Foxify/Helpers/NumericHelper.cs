using System;
using System.Globalization;

namespace Foxify.Helpers
{
    public static class NumericHelper
    {
        // Coba parse angka dengan InvariantCulture; kosong -> false
        public static bool TryParseDouble(string s, out double value)
        {
            value = double.NaN;
            if (string.IsNullOrWhiteSpace(s)) return false;

            // Hilangkan spasi, tanda ribuan umum
            var cleaned = s.Trim();

            // Jika ada koma sebagai desimal di beberapa data lokal,
            // coba replace koma -> titik sebagai opsi kedua.
            if (double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
                return true;

            cleaned = cleaned.Replace(',', '.');
            return double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        public static string ToStringInvariant(double v)
        {
            if (double.IsNaN(v)) return "";
            return v.ToString("G", CultureInfo.InvariantCulture);
        }
    }
}
