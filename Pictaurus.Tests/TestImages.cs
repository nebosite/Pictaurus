using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.Serialization;

namespace Pictaurus.Tests
{
    /// <summary>Writes small real image files into a temp folder, and deletes them on Dispose.</summary>
    internal sealed class TestImages : IDisposable
    {
        public TestImages()
        {
            Directory = Path.Combine(Path.GetTempPath(), "PictaurusImageTests-" + Guid.NewGuid());
            System.IO.Directory.CreateDirectory(Directory);
        }

        public string Directory { get; private set; }

        /// <summary>A JPEG of the given size: left half red, right half blue. Orientation 0 means no tag.</summary>
        public string Jpeg(string name, int width, int height, int orientation = 0)
        {
            string path = Path.Combine(Directory, name);
            using (var bitmap = new Bitmap(width, height))
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.FillRectangle(Brushes.Red, 0, 0, width / 2, height);
                    g.FillRectangle(Brushes.Blue, width / 2, 0, width - width / 2, height);
                }
                if (orientation != 0) bitmap.SetPropertyItem(OrientationTag(orientation));
                bitmap.Save(path, ImageFormat.Jpeg);
            }
            return path;
        }

        public string Bytes(string name, byte[] content)
        {
            string path = Path.Combine(Directory, name);
            File.WriteAllBytes(path, content);
            return path;
        }

        public void Dispose()
        {
            if (System.IO.Directory.Exists(Directory)) System.IO.Directory.Delete(Directory, true);
        }

        static PropertyItem OrientationTag(int orientation)
        {
            // PropertyItem has no public constructor.
            var item = (PropertyItem)FormatterServices.GetUninitializedObject(typeof(PropertyItem));
            item.Id = ExifOrientation.PropertyId;
            item.Type = 3; // SHORT
            item.Len = 2;
            item.Value = BitConverter.GetBytes((ushort)orientation);
            return item;
        }
    }
}
