using System;
using System.Globalization;
using System.IO;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Foxify.IO.Writers
{
    public class XlsxWriter : IDisposable
    {
        private SpreadsheetDocument _doc;
        private WorksheetPart _wsPart;
        private OpenXmlWriter _oxw;
        private uint _row = 1;
        private int _writtenSinceFlush = 0;
        private readonly int _flushEvery;
        private bool _disposed;

        // Kolom tanggal pada OUTPUT (index berdasar array baris yang dikirim ke WriteRow)
        private readonly int _dateColOutputIndex; // bisa -1 jika tidak ada kolom tanggal di output

        // Simpan 2 format:
        private readonly string _dotNetDateFormat; // untuk PARSING string → DateTime (sesuai App.config)
        private readonly string _excelDateFormat;  // untuk STYLE tampilan Excel

        private uint _dateStyleIndex = 0;          // 0 = default; date style diindex 1

        public XlsxWriter(string path, int flushEvery, int dateColOutputIndex, string dotNetDateFormat)
        {
            _dateColOutputIndex = dateColOutputIndex;
            _dotNetDateFormat = string.IsNullOrEmpty(dotNetDateFormat)
                                ? "yyyy-MM-dd HH:mm:ss.fff"
                                : dotNetDateFormat.Trim();
            _excelDateFormat = MapDotNetToExcelFormat(_dotNetDateFormat);

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(path)) File.Delete(path);

            _doc = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
            var wbPart = _doc.AddWorkbookPart();
            wbPart.Workbook = new Workbook();

            // Styles (include a date style)
            CreateStyles(wbPart);

            // Worksheet & writer
            _wsPart = wbPart.AddNewPart<WorksheetPart>();
            _oxw = OpenXmlWriter.Create(_wsPart);

            _oxw.WriteStartElement(new Worksheet());
            _oxw.WriteStartElement(new SheetData());

            var sheets = wbPart.Workbook.AppendChild(new Sheets());
            var relId = wbPart.GetIdOfPart(_wsPart);
            sheets.Append(new Sheet { Id = relId, SheetId = 1, Name = "Merged" });

            _flushEvery = Math.Max(1, flushEvery);
        }

        private void CreateStyles(WorkbookPart wbPart)
        {
            var styles = wbPart.AddNewPart<WorkbookStylesPart>();
            var stylesheet = new Stylesheet();

            // Numbering formats
            var nfs = new NumberingFormats();
            const uint DATE_FMT_ID = 165; // custom id >= 164
            var fmt = new NumberingFormat
            {
                NumberFormatId = DATE_FMT_ID,
                FormatCode = StringValue.FromString(_excelDateFormat)
            };
            nfs.Append(fmt);
            nfs.Count = (uint)nfs.ChildElements.Count;

            // Fonts/Fills/Borders minimal
            var fonts = new Fonts();
            fonts.Append(new Font());
            fonts.Count = (uint)fonts.ChildElements.Count;

            var fills = new Fills();
            fills.Append(new Fill(new PatternFill { PatternType = PatternValues.None }));
            fills.Append(new Fill(new PatternFill { PatternType = PatternValues.Gray125 }));
            fills.Count = (uint)fills.ChildElements.Count;

            var borders = new Borders();
            borders.Append(new Border());
            borders.Count = (uint)borders.ChildElements.Count;

            // CellFormats: [0]=default, [1]=date
            var cfs = new CellFormats();
            cfs.Append(new CellFormat());
            var dateCf = new CellFormat
            {
                NumberFormatId = DATE_FMT_ID,
                ApplyNumberFormat = true
            };
            cfs.Append(dateCf);
            cfs.Count = (uint)cfs.ChildElements.Count;
            _dateStyleIndex = 1;

            stylesheet.Append(nfs);
            stylesheet.Append(fonts);
            stylesheet.Append(fills);
            stylesheet.Append(borders);
            stylesheet.Append(cfs);

            styles.Stylesheet = stylesheet;
            styles.Stylesheet.Save();
        }

        public void WriteRow(string[] cells)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(XlsxWriter));
            if (cells == null) cells = new string[0];

            try
            {
                _oxw.WriteStartElement(new Row { RowIndex = _row });

                for (int i = 0; i < cells.Length; i++)
                {
                    // Jika index ini adalah kolom tanggal OUTPUT & bisa diparse PERSIS dgn DateFormat App.config
                    if (_dateColOutputIndex >= 0 && i == _dateColOutputIndex && TryParseExactDate(cells[i], _dotNetDateFormat, out double oa))
                    {
                        var cell = new Cell
                        {
                            CellReference = GetRef((uint)(i + 1), _row),
                            StyleIndex = _dateStyleIndex,
                            DataType = null, // number
                            CellValue = new CellValue(oa.ToString(CultureInfo.InvariantCulture))
                        };
                        _oxw.WriteElement(cell);
                    }
                    else
                    {
                        var v = Sanitize(cells[i]);
                        var cell = new Cell
                        {
                            CellReference = GetRef((uint)(i + 1), _row),
                            DataType = CellValues.InlineString,
                            InlineString = new InlineString { Text = new Text(v) }
                        };
                        _oxw.WriteElement(cell);
                    }
                }

                _oxw.WriteEndElement(); // Row
                _row++;

                _writtenSinceFlush++;
                if (_writtenSinceFlush >= _flushEvery)
                {
                    _writtenSinceFlush = 0; // OpenXmlWriter stream; tidak perlu Flush manual
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "Gagal menulis baris XLSX (kemungkinan karakter XML ilegal atau stream terputus). RowIndex=" + _row + ". Detail: " + ex.Message, ex);
            }
        }

        private static string GetRef(uint col, uint row)
        {
            string s = "";
            uint c = col;
            while (c > 0)
            {
                uint r = (c - 1) % 26;
                s = (char)('A' + r) + s;
                c = (c - 1) / 26;
            }
            return s + row.ToString(CultureInfo.InvariantCulture);
        }

        // Parse EXAKT sesuai DateFormat App.config → OA serial
        private static bool TryParseExactDate(string s, string dotNetFormat, out double oa)
        {
            oa = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;

            DateTime dt;
            try
            {
                dt = DateTime.ParseExact(s, dotNetFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal);
                oa = dt.ToOADate();
                return true;
            }
            catch
            {
                return false;
            }
        }

        // Hapus karakter ilegal XML 1.0 & batasi panjang 32767 (batas Excel)
        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (IsLegalXmlChar(ch)) sb.Append(ch);
            }
            if (sb.Length > 32767) sb.Length = 32767;
            return sb.ToString();
        }

        private static bool IsLegalXmlChar(int ch)
        {
            return ch == 0x9 || ch == 0xA || ch == 0xD ||
                   (ch >= 0x20 && ch <= 0xD7FF) ||
                   (ch >= 0xE000 && ch <= 0xFFFD);
        }

        // Pemetaan sederhana .NET → Excel custom format (untuk STYLE tampilan, bukan parsing)
        private static string MapDotNetToExcelFormat(string dotnet)
        {
            if (string.IsNullOrEmpty(dotnet)) return "yyyy-mm-dd hh:mm:ss";
            string fmt = dotnet;

            // Milidetik: Excel pakai .000 (bukan :000)
            fmt = fmt.Replace(":FFF", ".000").Replace(":fff", ".000");
            fmt = fmt.Replace("FFF", "000").Replace("fff", "000");

            // AM/PM
            fmt = fmt.Replace("tt", "AM/PM").Replace("TT", "AM/PM");

            // Y ke y
            fmt = fmt.Replace("YYYY", "yyyy").Replace("YY", "yy");

            // Hapus 'K' (timezone) jika ada
            fmt = fmt.Replace("K", "");

            // Normalisasi spasi
            while (fmt.Contains("  ")) fmt = fmt.Replace("  ", " ");

            // Excel lebih umum pakai huruf kecil, tapi case-insensitive—biarkan apa adanya.
            return fmt;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_oxw != null)
            {
                _oxw.WriteEndElement(); // SheetData
                _oxw.WriteEndElement(); // Worksheet
                _oxw.Close();
                _oxw = null;
            }

            if (_doc != null)
            {
                _doc.WorkbookPart.Workbook.Save();
                _doc.Close();
                _doc.Dispose();
                _doc = null;
            }
        }
    }
}
