using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml;

namespace Foxify.IO.Readers
{
    public static class XlsxReader
    {
        public static IEnumerable<string[]> ReadRows(string path)
        {
            return new XlsxRowEnumerable(path);
        }

        private sealed class XlsxRowEnumerable : IEnumerable<string[]>
        {
            private readonly string _path;
            public XlsxRowEnumerable(string path) { _path = path; }
            public IEnumerator<string[]> GetEnumerator() { return new XlsxRowEnumerator(_path); }
            IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
        }

        private sealed class XlsxRowEnumerator : IEnumerator<string[]>
        {
            private readonly string _path;

            private SpreadsheetDocument _doc;
            private WorkbookPart _wbPart;
            private SharedStringTable _sst;
            private WorksheetPart _wsPart;
            private OpenXmlReader _reader;

            private string[] _current;

            public XlsxRowEnumerator(string path) { _path = path; }

            public string[] Current { get { return _current; } }
            object IEnumerator.Current { get { return _current; } }

            public bool MoveNext()
            {
                // Buka file & siapkan reader hanya sekali (saat MoveNext pertama)
                if (_doc == null)
                {
                    _doc = SpreadsheetDocument.Open(_path, false);
                    _wbPart = _doc.WorkbookPart;
                    _sst = (_wbPart.SharedStringTablePart != null)
                         ? _wbPart.SharedStringTablePart.SharedStringTable
                         : null;

                    var sheet = _wbPart.Workbook.Sheets.Elements<Sheet>().FirstOrDefault();
                    if (sheet == null) { _current = null; return false; }

                    _wsPart = (WorksheetPart)_wbPart.GetPartById(sheet.Id);
                    _reader = OpenXmlReader.Create(_wsPart);
                }

                while (_reader.Read())
                {
                    if (_reader.ElementType == typeof(Row))
                    {
                        var row = (Row)_reader.LoadCurrentElement(); // muat satu Row DOM
                        _current = RowToValues(row, _sst);
                        return true;
                    }
                }

                _current = null;
                return false;
            }

            public void Reset() { throw new NotSupportedException(); }

            public void Dispose()
            {
                try { if (_reader != null) _reader.Close(); } catch { }
                _reader = null;

                try
                {
                    if (_doc != null)
                    {
                        _doc.Close();
                        _doc.Dispose();
                    }
                }
                catch { }
                _doc = null;
            }
        }

        // ==== helper konversi row ====

        private static string[] RowToValues(Row row, SharedStringTable sst)
        {
            var list = new List<string>();
            uint expectedCol = 1;

            foreach (var c in row.Elements<Cell>())
            {
                uint colIndex = GetColumnIndex(c.CellReference);
                while (expectedCol < colIndex)
                {
                    list.Add("");
                    expectedCol++;
                }
                list.Add(GetCellText(c, sst));
                expectedCol++;
            }
            return list.ToArray();
        }

        private static string GetCellText(Cell cell, SharedStringTable sst)
        {
            if (cell == null) return "";
            var t = cell.DataType != null ? cell.DataType.Value : CellValues.Number;

            if (t == CellValues.SharedString)
            {
                int idx;
                if (cell.CellValue != null && int.TryParse(cell.CellValue.Text, out idx))
                {
                    if (sst != null && idx >= 0 && idx < sst.ChildElements.Count)
                        return sst.ChildElements[idx].InnerText ?? "";
                }
                return "";
            }
            else if (t == CellValues.InlineString)
            {
                return cell.InlineString != null ? cell.InlineString.InnerText : "";
            }
            else
            {
                return cell.CellValue != null ? cell.CellValue.Text : "";
            }
        }

        private static uint GetColumnIndex(string cellRef)
        {
            if (string.IsNullOrEmpty(cellRef)) return 0;
            uint col = 0;
            for (int i = 0; i < cellRef.Length; i++)
            {
                char ch = cellRef[i];
                if (ch >= 'A' && ch <= 'Z')
                    col = col * 26 + (uint)(ch - 'A' + 1);
                else if (ch >= 'a' && ch <= 'z')
                    col = col * 26 + (uint)(ch - 'a' + 1);
                else
                    break;
            }
            return col;
        }
    }
}
