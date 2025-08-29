using System;
using System.Collections.Generic;

namespace Foxify.Helpers
{
    public static class ColumnSelector
    {
        // Parse "0,2,5" menjadi list indeks unik & ascending.
        public static List<int> Parse(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return new List<int>();
            var set = new SortedSet<int>();
            var parts = raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                int idx;
                if (int.TryParse(p.Trim(), out idx) && idx >= 0)
                    set.Add(idx);
            }
            return new List<int>(set);
        }

        // Bangun seleksi efektif: jika list kosong -> return null (artinya ambil semua).
        // Jika ada list -> pastikan DateIndex ikut di list, lalu return array ascending.
        public static int[] BuildEffectiveSelection(List<int> selected, int dateIndex)
        {
            if (selected == null || selected.Count == 0)
                return null; // null => ambil semua kolom

            var set = new SortedSet<int>(selected);
            if (dateIndex >= 0) set.Add(dateIndex);
            var arr = new int[set.Count];
            set.CopyTo(arr);
            return arr;
        }

        // Proyeksi baris ke kolom-kolom yang dipilih.
        // Jika selection==null -> kembalikan row asli (tanpa copy).
        public static string[] ProjectRow(string[] row, int[] selection)
        {
            if (selection == null) return row;
            var outRow = new string[selection.Length];
            for (int i = 0; i < selection.Length; i++)
            {
                int c = selection[i];
                outRow[i] = (row != null && c >= 0 && c < row.Length) ? (row[c] ?? "") : "";
            }
            return outRow;
        }
    }
}
