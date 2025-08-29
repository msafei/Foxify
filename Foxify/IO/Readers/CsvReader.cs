using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Foxify.IO.Readers
{
    public static class CsvReader
    {
        public static IEnumerable<string[]> ReadRows(string path)
        {
            return new CsvRowEnumerable(path);
        }

        private sealed class CsvRowEnumerable : IEnumerable<string[]>
        {
            private readonly string _path;
            public CsvRowEnumerable(string path) { _path = path; }
            public IEnumerator<string[]> GetEnumerator() { return new CsvRowEnumerator(_path); }
            IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
        }

        private sealed class CsvRowEnumerator : IEnumerator<string[]>
        {
            private readonly string _path;
            private StreamReader _sr;
            private string[] _current;

            public CsvRowEnumerator(string path) { _path = path; }

            public string[] Current { get { return _current; } }
            object IEnumerator.Current { get { return _current; } }

            public bool MoveNext()
            {
                if (_sr == null)
                    _sr = new StreamReader(_path, Encoding.UTF8, true, 1 << 16);

                string line = _sr.ReadLine();
                if (line == null)
                {
                    _current = null;
                    return false;
                }

                _current = SplitCsv(line);
                return true;
            }

            public void Reset() { throw new NotSupportedException(); }

            public void Dispose()
            {
                try { if (_sr != null) _sr.Dispose(); }
                catch { }
                _sr = null;
            }
        }

        private static string[] SplitCsv(string line)
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            bool inQuote = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            sb.Append('"'); i++;
                        }
                        else
                        {
                            inQuote = false;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                else
                {
                    if (c == ',')
                    {
                        list.Add(sb.ToString()); sb.Length = 0;
                    }
                    else if (c == '"')
                    {
                        inQuote = true;
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
            }

            list.Add(sb.ToString());
            return list.ToArray();
        }
    }
}
