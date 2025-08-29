using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using Foxify.Helpers;
using Foxify.IO.Readers;
using Foxify.IO.Writers;
using Foxify.Models;

namespace Foxify.Services
{
    public class MergeService
    {
        private readonly MergeOptions _opt;

        public MergeService(MergeOptions options)
        {
            _opt = options;
        }

        /// <summary>
        /// Proses merge/aggregate dan mengembalikan path hasil:
        /// - Monthly : path FILE output
        /// - Weekly  : path FOLDER output (berisi banyak file W1..Wn)
        /// </summary>
        public string Merge(
            IList<string> inputFiles,
            string userOutputBaseName,
            string periodMode,
            string outputFormatFromUI,
            Action<string> report,          // progress callback
            CancellationToken token
        )
        {
            if (inputFiles == null || inputFiles.Count == 0)
                throw new InvalidOperationException("No input files.");

            token.ThrowIfCancellationRequested();

            if (!string.IsNullOrWhiteSpace(userOutputBaseName))
                _opt.OutputBaseName = userOutputBaseName.Trim();
            if (!string.IsNullOrWhiteSpace(periodMode))
                _opt.PeriodMode = periodMode;
            if (!string.IsNullOrWhiteSpace(outputFormatFromUI))
                _opt.OutputFormat = outputFormatFromUI.ToLowerInvariant();

            // Seleksi kolom efektif (null => semua); DateIndex selalu ikut
            int[] selection = ColumnSelector.BuildEffectiveSelection(_opt.SelectedColumns, _opt.DateIndex);
            string statMode = NormalizeStatMode(_opt.StatFunction);

            // Tentukan index kolom tanggal PADA OUTPUT (bisa bergeser bila pakai selection)
            int dateOutputIndex = ResolveDateOutputIndex(selection, _opt.DateIndex);

            // ===== Header =====
            reportSafe(report, "Determining header source...");
            token.ThrowIfCancellationRequested();

            List<string[]> headerRows;

            if (!string.IsNullOrEmpty(_opt.SelectedHeaderTemplatePath))
            {
                reportSafe(report, "Using HEADER TEMPLATE: " + _opt.SelectedHeaderTemplateName);
                headerRows = LoadHeaderFromTemplate(_opt.SelectedHeaderTemplatePath, report, token);
            }
            else
            {
                string headerFile = ResolveHeaderSource(inputFiles);
                int headerFirst = Math.Max(1, _opt.HeaderStartRow);
                int headerLast = headerFirst + Math.Max(0, _opt.HeaderRowCount) - 1;
                reportSafe(report, "Reading header from input file: " + Path.GetFileName(headerFile));
                headerRows = TakeRows(headerFile, headerFirst, headerLast);
            }

            token.ThrowIfCancellationRequested();

            bool writeXlsx = _opt.OutputFormat == "xlsx";

            if (string.Equals(_opt.PeriodMode, "Weekly", StringComparison.OrdinalIgnoreCase))
            {
                // MULTI FILE (per minggu)
                reportSafe(report, "Weekly mode: splitting output by week (Monday–Sunday)...");
                string outDir = string.IsNullOrEmpty(_opt.OutputDirectory) ? Environment.CurrentDirectory : _opt.OutputDirectory;
                Directory.CreateDirectory(outDir);

                // Proyeksikan header sekali
                var headerProjected = new List<string[]>();
                foreach (var hr in headerRows)
                    headerProjected.Add(ColumnSelector.ProjectRow(hr, selection));

                if (statMode == "onlymerge")
                {
                    MergeWeekly_ByRows(inputFiles, headerProjected, selection, dateOutputIndex, writeXlsx, statMode, outDir, report, token);
                }
                else
                {
                    Dictionary<string, ColumnStats[]> table;
                    int maxCols;
                    AggregatePerDay(inputFiles, report, token, out table, out maxCols);
                    MergeWeekly_FromAggregated(table, maxCols, statMode, headerProjected, selection, dateOutputIndex, writeXlsx, outDir, report, token);
                }

                reportSafe(report, "Weekly merge finished. Output folder: " + outDir);
                return outDir; // MainForm akan buka folder
            }
            else
            {
                // SINGLE FILE (Monthly)
                reportSafe(report, "Monthly mode: single output file...");
                string finalOutputPath = ResolveOutputPathFromData(
                    inputFiles, _opt.OutputDirectory, _opt.OutputBaseName, _opt.PeriodMode, _opt.OutputFormat, statMode, report, token);

                reportSafe(report, "Opening output writer: " + finalOutputPath);

                if (writeXlsx)
                {
                    using (var writer = new XlsxWriter(finalOutputPath, _opt.FlushEveryNRows, dateOutputIndex, _opt.DateFormat))
                    {
                        foreach (var hr in headerRows)
                            writer.WriteRow(ColumnSelector.ProjectRow(hr, selection));

                        if (statMode == "onlymerge")
                        {
                            WriteDataRows(inputFiles, writer.WriteRow, report, token, selection);
                        }
                        else
                        {
                            Dictionary<string, ColumnStats[]> table;
                            int maxCols;
                            AggregatePerDay(inputFiles, report, token, out table, out maxCols);
                            WriteAggregatedRows(table, maxCols, statMode, writer.WriteRow, report, token, selection);
                        }
                    }
                }
                else
                {
                    using (var writer = new CsvWriter(finalOutputPath, _opt.FlushEveryNRows))
                    {
                        foreach (var hr in headerRows)
                            writer.WriteRow(ColumnSelector.ProjectRow(hr, selection));

                        if (statMode == "onlymerge")
                        {
                            WriteDataRows(inputFiles, writer.WriteRow, report, token, selection);
                        }
                        else
                        {
                            Dictionary<string, ColumnStats[]> table;
                            int maxCols;
                            AggregatePerDay(inputFiles, report, token, out table, out maxCols);
                            WriteAggregatedRows(table, maxCols, statMode, writer.WriteRow, report, token, selection);
                        }
                    }
                }

                // Bersih-bersih dan GC opsional
                reportSafe(report, "Releasing header references...");
                if (headerRows != null)
                {
                    headerRows.Clear();
                    headerRows = null;
                }

                if (_opt.ForceGCOnComplete)
                {
                    reportSafe(report, "Final memory flush (GC)...");
                    try { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); } catch { }
                }

                reportSafe(report, "Done: " + finalOutputPath);
                return finalOutputPath; // MainForm akan buka file (Explorer select)
            }
        }

        // =========================
        // WEEKLY (MergeOnly) — streaming rows ke writer mingguan
        // =========================
        private void MergeWeekly_ByRows(
            IList<string> files,
            List<string[]> headerProjected,
            int[] selection,
            int dateOutputIndex,
            bool writeXlsx,
            string statMode,
            string outDir,
            Action<string> report,
            CancellationToken token)
        {
            var writers = new Dictionary<string, IDisposable>(StringComparer.OrdinalIgnoreCase);
            var writeActions = new Dictionary<string, Action<string[]>>(StringComparer.OrdinalIgnoreCase);
            string fallbackKey = "__NO_DATE__";

            // Uniqueness global
            HashSet<string> seenKeys = null;
            if (_opt.EnsureUniqueKey && _opt.UniqueKeyColumns != null && _opt.UniqueKeyColumns.Count > 0)
                seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            else if (_opt.EnsureUniqueDate)
                seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string> ensureWriter = key =>
            {
                if (writeActions.ContainsKey(key)) return;

                string path;
                if (key == fallbackKey)
                {
                    path = Path.Combine(outDir, BuildFileName_NoDate(_opt.OutputBaseName, statMode, _opt.OutputFormat));
                }
                else
                {
                    // key: yyyyMM|MMM.yyyy|Wn
                    var parts = key.Split('|');
                    string monYear = parts[1];
                    string wToken = parts[2];
                    string fileName = monYear + "-" + _opt.OutputBaseName + "-" + StatToken(statMode) + "-" + wToken + ((_opt.OutputFormat == "xlsx") ? ".xlsx" : ".csv");
                    path = Path.Combine(outDir, fileName);
                }

                if (writeXlsx)
                {
                    var wr = new XlsxWriter(path, _opt.FlushEveryNRows, dateOutputIndex, _opt.DateFormat);
                    writers[key] = wr;
                    writeActions[key] = wr.WriteRow;
                    foreach (var hr in headerProjected) wr.WriteRow(hr);
                }
                else
                {
                    var wr = new CsvWriter(path, _opt.FlushEveryNRows);
                    writers[key] = wr;
                    writeActions[key] = wr.WriteRow;
                    foreach (var hr in headerProjected) wr.WriteRow(hr);
                }
            };

            for (int f = 0; f < files.Count; f++)
            {
                token.ThrowIfCancellationRequested();

                string path = files[f];
                bool isCsv = string.Equals(Path.GetExtension(path), ".csv", StringComparison.OrdinalIgnoreCase);
                string shortName = Path.GetFileName(path);

                reportSafe(report, "Weekly merge: " + shortName);

                int rowIndex = 1;
                long written = 0;

                foreach (var row in ReadRowsStreaming(path, isCsv))
                {
                    token.ThrowIfCancellationRequested();
                    if (rowIndex < _opt.DataStartRow) { rowIndex++; continue; }

                    if (!string.IsNullOrEmpty(_opt.DeleteSymbolsDataRow))
                        SymbolCleaner.CleanRow(row, _opt.DeleteSymbolsDataRow);

                    if (!FilterParser.MatchAll(_opt.ParsedRules, row)) { rowIndex++; continue; }

                    DateTime dt;
                    string keyWeek;
                    if (TryParseFlexibleFromRow(row, out dt))
                    {
                        row[_opt.DateIndex] = dt.ToString(
                            string.IsNullOrWhiteSpace(_opt.DateFormat) ? "yyyy-MM-dd HH:mm:ss.fff" : _opt.DateFormat.Trim(),
                            CultureInfo.InvariantCulture);
                        keyWeek = BuildWeekKey(dt);
                    }
                    else
                    {
                        keyWeek = fallbackKey;
                    }

                    // Uniqueness (global)
                    if (seenKeys != null)
                    {
                        string uniqueKey;
                        if (TryBuildUniqueKey(row, out uniqueKey))
                        {
                            if (uniqueKey.Length > 0 && seenKeys.Contains(uniqueKey)) { rowIndex++; continue; }
                            if (uniqueKey.Length > 0) seenKeys.Add(uniqueKey);
                        }
                    }

                    ensureWriter(keyWeek);
                    writeActions[keyWeek](ColumnSelector.ProjectRow(row, selection));

                    rowIndex++;
                    written++;
                    if ((written % 2000) == 0)
                        reportSafe(report, "  written " + written + " rows...");
                }

                reportSafe(report, "Finished file: " + shortName + " (written " + written + " rows).");
            }

            foreach (var d in writers.Values) d.Dispose();
        }

        // =========================
        // WEEKLY (Aggregated per day)
        // =========================
        private void MergeWeekly_FromAggregated(
            Dictionary<string, ColumnStats[]> table,
            int maxCols,
            string statMode,
            List<string[]> headerProjected,
            int[] selection,
            int dateOutputIndex,
            bool writeXlsx,
            string outDir,
            Action<string> report,
            CancellationToken token)
        {
            var writers = new Dictionary<string, IDisposable>(StringComparer.OrdinalIgnoreCase);
            var writeActions = new Dictionary<string, Action<string[]>>(StringComparer.OrdinalIgnoreCase);
            string fallbackKey = "__NO_DATE__";

            Action<string> ensureWriter = key =>
            {
                if (writeActions.ContainsKey(key)) return;

                string path;
                if (key == fallbackKey)
                {
                    path = Path.Combine(outDir, BuildFileName_NoDate(_opt.OutputBaseName, statMode, _opt.OutputFormat));
                }
                else
                {
                    var parts = key.Split('|');
                    string monYear = parts[1];
                    string wToken = parts[2];
                    string fileName = monYear + "-" + _opt.OutputBaseName + "-" + StatToken(statMode) + "-" + wToken + ((_opt.OutputFormat == "xlsx") ? ".xlsx" : ".csv");
                    path = Path.Combine(outDir, fileName);
                }

                if (writeXlsx)
                {
                    var wr = new XlsxWriter(path, _opt.FlushEveryNRows, dateOutputIndex, _opt.DateFormat);
                    writers[key] = wr;
                    writeActions[key] = wr.WriteRow;
                    foreach (var hr in headerProjected) wr.WriteRow(hr);
                }
                else
                {
                    var wr = new CsvWriter(path, _opt.FlushEveryNRows);
                    writers[key] = wr;
                    writeActions[key] = wr.WriteRow;
                    foreach (var hr in headerProjected) wr.WriteRow(hr);
                }
            };

            // Urutkan tanggal ASC
            var keys = table.Keys.ToList();
            keys.Sort((a, b) =>
            {
                DateTime da, db;
                if (DateTime.TryParseExact(a, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out da) &&
                    DateTime.TryParseExact(b, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out db))
                    return da.CompareTo(db);
                return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });

            foreach (var day in keys)
            {
                token.ThrowIfCancellationRequested();

                DateTime dtx;
                string writerKey = fallbackKey;
                if (DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dtx))
                {
                    writerKey = BuildWeekKey(dtx);
                }

                ensureWriter(writerKey);

                var arr = table[day];

                if (selection == null)
                {
                    var outRow = new string[maxCols];

                    if (_opt.DateIndex >= 0 && _opt.DateIndex < maxCols)
                    {
                        if (dtx != default(DateTime))
                            outRow[_opt.DateIndex] = dtx.ToString(_opt.DateFormat, CultureInfo.InvariantCulture);
                        else
                            outRow[_opt.DateIndex] = day;
                    }

                    for (int c = 0; c < maxCols; c++)
                    {
                        if (c == _opt.DateIndex) continue;
                        var cs = (arr != null && c < arr.Length) ? arr[c] : null;
                        if (cs == null || !cs.HasValue) { outRow[c] = ""; continue; }

                        double val;
                        switch (statMode)
                        {
                            case "average": val = cs.Average(); break;
                            case "sum": val = cs.Sum; break;
                            case "min": val = cs.Min; break;
                            case "max": val = cs.Max; break;
                            default: val = cs.Sum; break;
                        }
                        outRow[c] = NumericHelper.ToStringInvariant(val);
                    }

                    writeActions[writerKey](outRow);
                }
                else
                {
                    var outRow = new string[selection.Length];
                    for (int i = 0; i < selection.Length; i++)
                    {
                        int cOrig = selection[i];
                        if (cOrig == _opt.DateIndex)
                        {
                            if (dtx != default(DateTime))
                                outRow[i] = dtx.ToString(_opt.DateFormat, CultureInfo.InvariantCulture);
                            else
                                outRow[i] = day;
                            continue;
                        }

                        var cs = (arr != null && cOrig >= 0 && cOrig < arr.Length) ? arr[cOrig] : null;
                        if (cs == null || !cs.HasValue) { outRow[i] = ""; continue; }

                        double val;
                        switch (statMode)
                        {
                            case "average": val = cs.Average(); break;
                            case "sum": val = cs.Sum; break;
                            case "min": val = cs.Min; break;
                            case "max": val = cs.Max; break;
                            default: val = cs.Sum; break;
                        }
                        outRow[i] = NumericHelper.ToStringInvariant(val);
                    }

                    writeActions[writerKey](outRow);
                }
            }

            foreach (var d in writers.Values) d.Dispose();
            table.Clear();
        }

        // =========================
        // Loop tulis data biasa (Monthly)
        // =========================
        private void WriteDataRows(
            IList<string> files,
            Action<string[]> writeRow,
            Action<string> report,
            CancellationToken token,
            int[] selection
        )
        {
            // HashSet key global (case-insensitive)
            HashSet<string> seenKeys = null;
            if (_opt.EnsureUniqueKey && _opt.UniqueKeyColumns != null && _opt.UniqueKeyColumns.Count > 0)
                seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            else if (_opt.EnsureUniqueDate)
                seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int f = 0; f < files.Count; f++)
            {
                token.ThrowIfCancellationRequested();

                string path = files[f];
                bool isCsv = string.Equals(Path.GetExtension(path), ".csv", StringComparison.OrdinalIgnoreCase);
                string shortName = Path.GetFileName(path);

                reportSafe(report, "Processing file (" + (f + 1) + "/" + files.Count + "): " + shortName);

                int rowIndex = 1;
                long writtenForFile = 0;

                foreach (var row in ReadRowsStreaming(path, isCsv))
                {
                    token.ThrowIfCancellationRequested();

                    if (rowIndex < _opt.DataStartRow) { rowIndex++; continue; }

                    if (!string.IsNullOrEmpty(_opt.DeleteSymbolsDataRow))
                        SymbolCleaner.CleanRow(row, _opt.DeleteSymbolsDataRow);

                    if (!FilterParser.MatchAll(_opt.ParsedRules, row)) { rowIndex++; continue; }

                    // Normalisasi tanggal (kalau valid) ke format output
                    NormalizeDateInRowFlexible(row);

                    // Enforce uniqueness
                    if (seenKeys != null)
                    {
                        string key;
                        if (TryBuildUniqueKey(row, out key))
                        {
                            if (key.Length > 0 && seenKeys.Contains(key)) { rowIndex++; continue; }
                            if (key.Length > 0) seenKeys.Add(key);
                        }
                    }

                    writeRow(ColumnSelector.ProjectRow(row, selection));

                    rowIndex++;
                    writtenForFile++;

                    if ((writtenForFile % 1000) == 0)
                        reportSafe(report, "  " + shortName + " -> " + writtenForFile + " rows written...");
                }

                reportSafe(report, "Finished file: " + shortName + " (written " + writtenForFile + " rows).");
            }
        }

        // =========================
        // Agregasi per-hari (Monthly)
        // =========================
        private void AggregatePerDay(
            IList<string> files,
            Action<string> report,
            CancellationToken token,
            out Dictionary<string, ColumnStats[]> table,
            out int maxCols)
        {
            table = new Dictionary<string, ColumnStats[]>(StringComparer.OrdinalIgnoreCase);
            maxCols = 0;

            for (int f = 0; f < files.Count; f++)
            {
                token.ThrowIfCancellationRequested();

                string path = files[f];
                bool isCsv = string.Equals(Path.GetExtension(path), ".csv", StringComparison.OrdinalIgnoreCase);
                string shortName = Path.GetFileName(path);

                reportSafe(report, "Computing aggregation (" + (f + 1) + "/" + files.Count + "): " + shortName);

                int rowIndex = 1;
                long seenRows = 0;

                foreach (var row in ReadRowsStreaming(path, isCsv))
                {
                    token.ThrowIfCancellationRequested();

                    if (rowIndex < _opt.DataStartRow) { rowIndex++; continue; }

                    if (!string.IsNullOrEmpty(_opt.DeleteSymbolsDataRow))
                        SymbolCleaner.CleanRow(row, _opt.DeleteSymbolsDataRow);

                    if (!FilterParser.MatchAll(_opt.ParsedRules, row)) { rowIndex++; continue; }

                    string dayKey;
                    if (!TryGetDayKeyFlexible(row, out dayKey))
                    {
                        rowIndex++; continue; // skip jika tanggal invalid
                    }

                    if (row.Length > maxCols) maxCols = row.Length;

                    ColumnStats[] arr;
                    if (!table.TryGetValue(dayKey, out arr))
                    {
                        arr = new ColumnStats[row.Length];
                        table[dayKey] = arr;
                    }
                    else if (arr.Length < row.Length)
                    {
                        var newArr = new ColumnStats[row.Length];
                        Array.Copy(arr, newArr, arr.Length);
                        arr = newArr;
                        table[dayKey] = arr;
                    }

                    // Isi agregat per kolom (kecuali kolom tanggal)
                    for (int c = 0; c < row.Length; c++)
                    {
                        if (c == _opt.DateIndex) continue;
                        double v;
                        if (NumericHelper.TryParseDouble(row[c], out v))
                        {
                            if (arr[c] == null) arr[c] = new ColumnStats();
                            arr[c].Add(v);
                        }
                    }

                    rowIndex++;
                    seenRows++;

                    if ((seenRows % 2000) == 0)
                        reportSafe(report, "  " + shortName + " -> processed " + seenRows + " rows...");
                }

                reportSafe(report, "Aggregation finished: " + shortName);
            }
        }

        private void WriteAggregatedRows(
            Dictionary<string, ColumnStats[]> table,
            int maxCols,
            string statMode,
            Action<string[]> writeRow,
            Action<string> report,
            CancellationToken token,
            int[] selection
        )
        {
            // Urutkan tanggal ASC
            var keys = table.Keys.ToList();
            keys.Sort((a, b) =>
            {
                DateTime da, db;
                if (DateTime.TryParseExact(a, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out da) &&
                    DateTime.TryParseExact(b, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out db))
                    return da.CompareTo(db);
                return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });

            foreach (var day in keys)
            {
                token.ThrowIfCancellationRequested();

                var arr = table[day];

                if (selection == null)
                {
                    var outRow = new string[maxCols];

                    if (_opt.DateIndex >= 0 && _opt.DateIndex < maxCols)
                    {
                        DateTime dtx;
                        if (DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dtx))
                            outRow[_opt.DateIndex] = dtx.ToString(_opt.DateFormat, CultureInfo.InvariantCulture);
                        else
                            outRow[_opt.DateIndex] = day;
                    }

                    for (int c = 0; c < maxCols; c++)
                    {
                        if (c == _opt.DateIndex) continue;
                        var cs = (arr != null && c < arr.Length) ? arr[c] : null;
                        if (cs == null || !cs.HasValue) { outRow[c] = ""; continue; }

                        double val;
                        switch (statMode)
                        {
                            case "average": val = cs.Average(); break;
                            case "sum": val = cs.Sum; break;
                            case "min": val = cs.Min; break;
                            case "max": val = cs.Max; break;
                            default: val = cs.Sum; break;
                        }
                        outRow[c] = NumericHelper.ToStringInvariant(val);
                    }

                    writeRow(outRow);
                }
                else
                {
                    var outRow = new string[selection.Length];
                    for (int i = 0; i < selection.Length; i++)
                    {
                        int cOrig = selection[i];
                        if (cOrig == _opt.DateIndex)
                        {
                            DateTime dtx;
                            if (DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dtx))
                                outRow[i] = dtx.ToString(_opt.DateFormat, CultureInfo.InvariantCulture);
                            else
                                outRow[i] = day;
                            continue;
                        }

                        var cs = (arr != null && cOrig >= 0 && cOrig < arr.Length) ? arr[cOrig] : null;
                        if (cs == null || !cs.HasValue) { outRow[i] = ""; continue; }

                        double val;
                        switch (statMode)
                        {
                            case "average": val = cs.Average(); break;
                            case "sum": val = cs.Sum; break;
                            case "min": val = cs.Min; break;
                            case "max": val = cs.Max; break;
                            default: val = cs.Sum; break;
                        }
                        outRow[i] = NumericHelper.ToStringInvariant(val);
                    }

                    writeRow(outRow);
                }
            }

            table.Clear();
        }

        // =========================
        // Parsing/normalisasi tanggal FLEX
        // =========================
        private bool TryParseFlexibleFromRow(string[] row, out DateTime dt)
        {
            dt = default(DateTime);
            if (_opt.DateIndex < 0 || row == null || _opt.DateIndex >= row.Length) return false;

            var raw = row[_opt.DateIndex];
            if (string.IsNullOrEmpty(raw)) return false;

            var cleaned = CleanForDateParsing(raw);
            return DateFlexibleParser.TryParseFlexible(cleaned, _opt, out dt);
        }

        private bool TryGetDayKeyFlexible(string[] row, out string dayKey)
        {
            dayKey = "";
            DateTime dt;
            if (!TryParseFlexibleFromRow(row, out dt)) return false;

            dayKey = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            // normalize kolom tanggal ke output DateFormat (tetap string)
            row[_opt.DateIndex] = dt.ToString(
                string.IsNullOrWhiteSpace(_opt.DateFormat) ? "yyyy-MM-dd HH:mm:ss.fff" : _opt.DateFormat.Trim(),
                CultureInfo.InvariantCulture);
            return true;
        }

        private void NormalizeDateInRowFlexible(string[] row)
        {
            if (_opt.DateIndex >= 0 && _opt.DateIndex < row.Length)
            {
                DateTime dt;
                if (TryParseFlexibleFromRow(row, out dt))
                {
                    row[_opt.DateIndex] = dt.ToString(
                        string.IsNullOrWhiteSpace(_opt.DateFormat) ? "yyyy-MM-dd HH:mm:ss.fff" : _opt.DateFormat.Trim(),
                        CultureInfo.InvariantCulture);
                }
            }
        }

        // =========================
        // Header Template Loader
        // =========================
        private List<string[]> LoadHeaderFromTemplate(string templatePath, Action<string> report, CancellationToken token)
        {
            if (!File.Exists(templatePath))
                throw new FileNotFoundException("Header template not found: " + templatePath);

            var list = new List<string[]>();
            int idx = 1;

            foreach (var row in XlsxReader.ReadRows(templatePath))
            {
                token.ThrowIfCancellationRequested();

                if (row == null || row.Length == 0) break;

                bool allEmpty = true;
                for (int i = 0; i < row.Length; i++)
                {
                    if (!string.IsNullOrEmpty(row[i])) { allEmpty = false; break; }
                }
                if (allEmpty) break;

                list.Add(row);
                idx++;
                if (idx > 500) break;
            }

            if (list.Count == 0)
                throw new InvalidOperationException("Header template is empty or invalid: " + templatePath);

            reportSafe(report, "Header template rows: " + list.Count);
            return list;
        }

        // =========================
        // Cleaning helpers
        // =========================
        private string CleanForDateParsing(string s)
        {
            // 1) buang simbol sesuai DeleteSymbolsDataRow
            var t = CleanByDeleteSymbols(s);
            // 2) buang bracket/quote umum
            return DateNormalizer.Clean(t);
        }

        private string CleanByDeleteSymbols(string s)
        {
            if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(_opt.DeleteSymbolsDataRow)) return s ?? "";
            var set = new HashSet<char>(_opt.DeleteSymbolsDataRow);
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++) if (!set.Contains(s[i])) sb.Append(s[i]);
            return sb.ToString();
        }

        // =========================
        // Util lain
        // =========================
        private static void reportSafe(Action<string> report, string message)
        {
            if (report != null)
            {
                try { report(message); } catch { }
            }
        }

        private static IEnumerable<string[]> ReadRowsStreaming(string path, bool isCsv)
        {
            if (isCsv) return CsvReader.ReadRows(path);
            return XlsxReader.ReadRows(path);
        }

        private string ResolveHeaderSource(IList<string> files)
        {
            var hs = _opt.HeaderSource ?? "first";
            if (hs.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            {
                var target = hs.Substring(5).Trim();
                var exact = files.FirstOrDefault(p => string.Equals(Path.GetFileName(p), target, StringComparison.OrdinalIgnoreCase));
                if (exact == null) throw new FileNotFoundException("HeaderSource file not found: " + target);
                return exact;
            }
            return files[0]; // first
        }

        private List<string[]> TakeRows(string file, int startRow, int endRow)
        {
            var list = new List<string[]>();
            bool isCsv = string.Equals(Path.GetExtension(file), ".csv", StringComparison.OrdinalIgnoreCase);
            int idx = 1;
            foreach (var row in ReadRowsStreaming(file, isCsv))
            {
                if (idx >= startRow && idx <= endRow) list.Add(row);
                if (idx > endRow) break;
                idx++;
            }
            if (list.Count == 0)
                throw new InvalidOperationException("Header rows are empty. Check HeaderStartRow/HeaderRowCount/DataStartRow.");
            return list;
        }

        private string NormalizeStatMode(string s)
        {
            if (string.IsNullOrEmpty(s)) return "onlymerge";
            s = s.Trim().ToLowerInvariant();
            if (s == "average" || s == "avg") return "average";
            if (s == "sum") return "sum";
            if (s == "min") return "min";
            if (s == "max") return "max";
            return "onlymerge";
        }

        private static int ResolveDateOutputIndex(int[] selection, int originalDateIndex)
        {
            if (selection == null) return originalDateIndex;
            for (int i = 0; i < selection.Length; i++)
            {
                if (selection[i] == originalDateIndex) return i;
            }
            return -1; // should not happen
        }

        // =========================
        // Key & Naming Helpers (Weekly)
        // =========================
        private static string BuildFileName_NoDate(string baseName, string statMode, string fmt)
        {
            string calc = StatToken(statMode);
            return baseName + "-" + calc + ((fmt == "xlsx") ? ".xlsx" : ".csv");
        }

        /// <summary>Key mingguan: "yyyyMM|MMM.yyyy|Wn" (minggu Senin–Minggu).</summary>
        private static string BuildWeekKey(DateTime dt)
        {
            int w = GetWeekOfMonth_MondayStart(dt);
            string yyyymm = dt.ToString("yyyyMM", CultureInfo.InvariantCulture);
            string monYear = dt.ToString("MMM.yyyy", CultureInfo.InvariantCulture);
            return yyyymm + "|" + monYear + "|W" + w.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Hitung minggu ke- dalam bulan dengan start hari Senin.</summary>
        private static int GetWeekOfMonth_MondayStart(DateTime dt)
        {
            var first = new DateTime(dt.Year, dt.Month, 1);
            int offset = ((int)DayOfWeek.Monday - (int)first.DayOfWeek + 7) % 7;
            var firstMonday = first.AddDays(offset);
            if (dt.Date < firstMonday) return 1;
            return 1 + ((dt.Date - firstMonday).Days / 7);
        }

        // =========================
        // Output path dari tanggal + Calc suffix (Monthly / single file)
        // =========================
        private string ResolveOutputPathFromData(
            IList<string> files,
            string dir,
            string baseName,
            string periodMode,
            string fmt,
            string statMode,
            Action<string> report,
            CancellationToken token)
        {
            if (string.IsNullOrEmpty(dir)) dir = Environment.CurrentDirectory;

            DateTime? firstDate = null;

            // scan ringan: tanggal pertama yang lolos filter
            for (int f = 0; f < files.Count && firstDate == null; f++)
            {
                token.ThrowIfCancellationRequested();

                string path = files[f];
                bool isCsv = string.Equals(Path.GetExtension(path), ".csv", StringComparison.OrdinalIgnoreCase);

                int rowIndex = 1;
                foreach (var row in ReadRowsStreaming(path, isCsv))
                {
                    token.ThrowIfCancellationRequested();
                    if (rowIndex < _opt.DataStartRow) { rowIndex++; continue; }

                    if (!string.IsNullOrEmpty(_opt.DeleteSymbolsDataRow))
                        SymbolCleaner.CleanRow(row, _opt.DeleteSymbolsDataRow);

                    if (!FilterParser.MatchAll(_opt.ParsedRules, row)) { rowIndex++; continue; }

                    DateTime dt;
                    if (TryParseFlexibleFromRow(row, out dt))
                    {
                        firstDate = dt;
                        break;
                    }

                    rowIndex++;
                }
            }

            string calcToken = StatToken(statMode);
            string fileName;

            if (firstDate.HasValue)
            {
                var dt = firstDate.Value;
                string mon = dt.ToString("MMM", CultureInfo.InvariantCulture);
                string year = dt.ToString("yyyy", CultureInfo.InvariantCulture);
                string suffix = mon + "." + year + "-" + baseName + "-" + calcToken;
                fileName = suffix + ((fmt == "xlsx") ? ".xlsx" : ".csv");
                reportSafe(report, "Output named from data: " + fileName);
            }
            else
            {
                fileName = baseName + "-" + calcToken + ((fmt == "xlsx") ? ".xlsx" : ".csv");
                reportSafe(report, "No date found. Output: " + fileName);
            }

            Directory.CreateDirectory(dir);
            return Path.Combine(dir, fileName);
        }

        private static string StatToken(string statMode)
        {
            switch (statMode)
            {
                case "average": return "Average";
                case "sum": return "Sum";
                case "min": return "Min";
                case "max": return "Max";
                default: return "OnlyMerge";
            }
        }

        // ===== Unique Key builder =====
        private bool TryBuildUniqueKey(string[] row, out string key)
        {
            key = "";

            // Prioritas: UniqueKeyColumns jika aktif
            if (_opt.EnsureUniqueKey && _opt.UniqueKeyColumns != null && _opt.UniqueKeyColumns.Count > 0)
            {
                var parts = new List<string>(_opt.UniqueKeyColumns.Count);
                foreach (var c in _opt.UniqueKeyColumns)
                {
                    string v = (c >= 0 && c < row.Length) ? (row[c] ?? "") : "";
                    parts.Add(v.Trim());
                }

                bool allEmpty = true;
                for (int i = 0; i < parts.Count; i++)
                    if (parts[i].Length > 0) { allEmpty = false; break; }
                if (allEmpty) return false;

                key = string.Join("\u001F", parts); // Unit Separator
                return true;
            }

            // Fallback: DateIndex kalau EnsureUniqueDate
            if (_opt.EnsureUniqueDate)
            {
                if (_opt.DateIndex >= 0 && _opt.DateIndex < row.Length)
                {
                    string v = row[_opt.DateIndex] ?? "";
                    if (v.Length == 0) return false;
                    key = v.Trim();
                    return true;
                }
            }

            return false; // uniqueness tidak aktif
        }
    }
}
