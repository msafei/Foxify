using System.Collections.Generic;
using System.IO;

namespace Foxify.Infrastructure
{
    public static class FileEnumerator
    {
        public static List<string> ExpandFiles(System.Collections.Generic.IEnumerable<string> inputs)
        {
            var list = new List<string>();
            foreach (var i in inputs)
            {
                if (File.Exists(i))
                {
                    list.Add(i);
                }
                else if (Directory.Exists(i))
                {
                    list.AddRange(Directory.GetFiles(i, "*.xlsx", SearchOption.TopDirectoryOnly));
                    list.AddRange(Directory.GetFiles(i, "*.csv", SearchOption.TopDirectoryOnly));
                }
            }
            return list;
        }
    }
}
