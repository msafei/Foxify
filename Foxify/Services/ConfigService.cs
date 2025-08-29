using System;
using System.Configuration;
using Foxify.Helpers;
using Foxify.Models;

namespace Foxify.Services
{
    public class ConfigService
    {
        private static int ReadInt(string key, int def)
        {
            int v; return int.TryParse(ConfigurationManager.AppSettings[key], out v) ? v : def;
        }
        private static string ReadStr(string key, string def)
        {
            var v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(v) ? def : v;
        }
        private static bool ReadBool(string key, bool def)
        {
            bool b; return bool.TryParse(ConfigurationManager.AppSettings[key], out b) ? b : def;
        }

        public MergeOptions LoadOptions()
        {
            var opt = new MergeOptions();

            // Header & data start
            opt.HeaderStartRow = ReadInt("HeaderStartRow", 1);
            opt.HeaderRowCount = ReadInt("HeaderRowCount", 1);
            opt.DataStartRow = ReadInt("DataStartRow", Math.Max(2, opt.HeaderStartRow + opt.HeaderRowCount));
            opt.HeaderSource = ReadStr("HeaderSource", "first");

            // Date handling
            opt.DateIndex = ReadInt("DateIndex", 0);
            opt.DateFormat = ReadStr("DateFormat", "yyyy-MM-dd HH:mm:ss.fff");
            opt.DateFormatsRaw = ReadStr("DateFormats", "");
            opt.DateOrder = ReadStr("DateOrder", "Auto");
            opt.EnsureUniqueDate = ReadBool("EnsureUniqueDate", false);

            // Primary Key / Unique (baru)
            opt.EnsureUniqueKey = ReadBool("EnsureUniqueKey", false);
            var ukRaw = ReadStr("UniqueKeyColumns", ""); // contoh: "2,5,7"
            opt.UniqueKeyColumns = ColumnSelector.Parse(ukRaw);     // hasil: List<int>

            // Filters
            opt.FiltersRaw = ReadStr("Filters", "");
            opt.FilterMode = ReadStr("FilterMode", "exact");
            opt.ParsedRules = FilterParser.Parse(opt.FiltersRaw, opt.FilterMode);

            // Output
            opt.OutputFormat = ReadStr("OutputFormat", "xlsx").ToLowerInvariant();
            opt.OutputDirectory = ReadStr("OutputDirectory", Environment.CurrentDirectory);
            opt.OutputBaseName = ReadStr("OutputBaseName", "");

            // Streaming & UI
            opt.FlushEveryNRows = ReadInt("FlushEveryNRows", 100);
            opt.PeriodMode = ReadStr("DefaultPeriodMode", "Monthly");

            // Memory & cleaning
            opt.ForceGCOnComplete = ReadBool("ForceGCOnComplete", true);
            opt.DeleteSymbolsDataRow = ReadStr("DeleteSymbolsDataRow", "[]{}'");

            // Stats
            opt.StatFunction = ReadStr("StatFunction", "OnlyMerge");

            // Column selection
            var selRaw = ReadStr("SelectedColumns", "");
            opt.SelectedColumns = ColumnSelector.Parse(selRaw);

            // Header Template (UI)
            opt.SelectedHeaderTemplateName = null;
            opt.SelectedHeaderTemplatePath = null;

            return opt;
        }
    }
}
