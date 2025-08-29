using System;
using System.IO;
using System.Text;
using Foxify.Helpers;

namespace Foxify.IO.Writers
{
    public class CsvWriter : IDisposable
    {
        private readonly StreamWriter _sw;
        private int _writtenSinceFlush = 0;
        private readonly int _flushEvery;

        public CsvWriter(string path, int flushEvery)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            _sw = new StreamWriter(path, false, Encoding.UTF8, 1 << 16);
            _flushEvery = Math.Max(1, flushEvery);
        }

        public void WriteRow(string[] cells)
        {
            if (cells == null) cells = new string[0];
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0) _sw.Write(',');
                _sw.Write(CsvEscape.Escape(cells[i] ?? ""));
            }
            _sw.WriteLine();

            _writtenSinceFlush++;
            if (_writtenSinceFlush >= _flushEvery)
            {
                _sw.Flush();
                _writtenSinceFlush = 0;
            }
        }

        public void Flush() { _sw.Flush(); }

        public void Dispose()
        {
            _sw.Flush();
            _sw.Dispose();
        }
    }
}
