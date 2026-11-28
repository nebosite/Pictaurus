using System;
using System.IO;
using System.Linq;

namespace Pictaurus
{
    internal static class PictureCaption
    {
        /// <summary>The folder and file name, for example "Vacation 2019\IMG_0042.jpg".</summary>
        public static string FromPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            string[] parts = path.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            return string.Join("\\", parts.Skip(Math.Max(0, parts.Length - 2)));
        }
    }
}
