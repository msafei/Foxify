using System.Collections.Generic;

namespace Foxify.Models
{
    public class MergeOptions
    {
        // ===== Header & Data start =====
        public int HeaderStartRow;
        public int HeaderRowCount;
        public int DataStartRow;
        public string HeaderSource;

        // ===== Date handling =====
        public int DateIndex;
        public string DateFormat;
        public string DateFormatsRaw;
        public string DateOrder;
        public bool EnsureUniqueDate; // legacy (pakai DateIndex)

        // ===== Primary Key / Unique (BARU) =====
        // Jika EnsureUniqueKey = true dan UniqueKeyColumns berisi indeks,
        // maka keunikan didasarkan pada kolom-kolom ini (meng-override EnsureUniqueDate).
        public bool EnsureUniqueKey;
        public List<int> UniqueKeyColumns;

        // ===== Filters =====
        public string FiltersRaw;
        public string FilterMode;
        public List<FilterRule> ParsedRules;

        // ===== Output =====
        public string OutputFormat;
        public string OutputDirectory;
        public string OutputBaseName;

        // ===== Streaming =====
        public int FlushEveryNRows;

        // ===== UI period =====
        public string PeriodMode;

        // ===== Memory flush =====
        public bool ForceGCOnComplete;

        // ===== Cleaning data rows =====
        public string DeleteSymbolsDataRow;

        // ===== Statistik per hari =====
        public string StatFunction;

        // ===== Seleksi kolom output =====
        public List<int> SelectedColumns;

        // ===== Header Template (UI) =====
        public string SelectedHeaderTemplateName;
        public string SelectedHeaderTemplatePath;
    }
}
