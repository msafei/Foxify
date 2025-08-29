using System;
using System.Collections.Generic;
using System.IO;

namespace Foxify.Services
{
    public class HeaderTemplateInfo
    {
        /// <summary>Nama template (tanpa ekstensi).</summary>
        public string Name;

        /// <summary>Full path file template (.xlsx).</summary>
        public string Path;
    }

    /// <summary>
    /// Mengelola daftar template header (.xlsx) yang diletakkan di folder:
    /// {AppBase}\HeaderTemplates
    /// - Auto-create folder jika belum ada
    /// - Enumerasi semua *.xlsx sebagai pilihan template
    /// </summary>
    public class HeaderTemplateService
    {
        private readonly string _dir;

        /// <summary>
        /// Path folder template: {AppBase}\HeaderTemplates (dibuat otomatis bila belum ada).
        /// </summary>
        public string DirectoryPath { get { return _dir; } }

        public HeaderTemplateService()
        {
            _dir = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HeaderTemplates");
            EnsureDirectoryExists();
        }

        /// <summary>Mengembalikan daftar template (urut nama asc).</summary>
        public List<HeaderTemplateInfo> ListTemplates()
        {
            var list = new List<HeaderTemplateInfo>();
            if (!Directory.Exists(_dir)) return list;

            foreach (var file in Directory.EnumerateFiles(_dir, "*.xlsx"))
            {
                list.Add(new HeaderTemplateInfo
                {
                    Name = System.IO.Path.GetFileNameWithoutExtension(file),
                    Path = System.IO.Path.GetFullPath(file)
                });
            }

            // Urutkan berdasarkan nama (case-insensitive)
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return list;
        }

        /// <summary>Cari template berdasarkan nama (tanpa ekstensi), case-insensitive. Return null jika tidak ketemu.</summary>
        public HeaderTemplateInfo FindByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var target = name.Trim();

            if (!Directory.Exists(_dir)) return null;

            foreach (var file in Directory.EnumerateFiles(_dir, "*.xlsx"))
            {
                var fn = System.IO.Path.GetFileNameWithoutExtension(file);
                if (string.Equals(fn, target, StringComparison.OrdinalIgnoreCase))
                {
                    return new HeaderTemplateInfo
                    {
                        Name = fn,
                        Path = System.IO.Path.GetFullPath(file)
                    };
                }
            }
            return null;
        }

        private void EnsureDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(_dir))
                    Directory.CreateDirectory(_dir);
            }
            catch
            {
                // Diamkan saja: UI akan tetap bisa jalan, hanya daftar template kosong.
                // (Opsional) bisa lempar exception kalau ingin hard-fail.
            }
        }
    }
}
