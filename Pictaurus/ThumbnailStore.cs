using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Pictaurus
{
    /// <summary>
    /// Small thumbnails of the most recently shown pictures, newest first, one per picture.
    /// Kept on disk (a JPEG per picture plus a tab-separated index) so they survive restarts.
    /// Thread-safe: pictures are recorded from background threads.
    /// </summary>
    internal class ThumbnailStore
    {
        public const int DefaultCapacity = 200;
        public const int MaxThumbnailSize = 160;
        public const string IndexFileName = "index.tsv";

        readonly string _directory;
        readonly IClock _clock;
        readonly int _capacity;
        readonly object _lock = new object();
        readonly List<ThumbnailEntry> _entries = new List<ThumbnailEntry>(); // newest first

        public ThumbnailStore(string directory, IClock clock, int capacity = DefaultCapacity)
        {
            _directory = directory;
            _clock = clock;
            _capacity = capacity;
        }

        public static string DefaultDirectory => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pictaurus", "Thumbnails");

        string IndexPath => Path.Combine(_directory, IndexFileName);

        /// <summary>Reads the index from disk. Bad lines and entries whose thumbnail file is gone are dropped.</summary>
        public void Load()
        {
            lock (_lock)
            {
                _entries.Clear();
                if (!File.Exists(IndexPath)) return;

                string[] lines;
                try
                {
                    lines = File.ReadAllLines(IndexPath);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Log.Error("Can't read the thumbnail index; starting with none", e);
                    return;
                }

                foreach (string line in lines)
                {
                    ThumbnailEntry entry = ParseLine(line);
                    if (entry != null && File.Exists(Path.Combine(_directory, entry.FileName))) _entries.Add(entry);
                }
                _entries.Sort((a, b) => b.LastSeen.CompareTo(a.LastSeen));

                // A list saved under a larger capacity shrinks right away, not one picture at a time.
                try
                {
                    if (TrimToCapacity()) SaveIndex();
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Log.Error("Couldn't trim the thumbnail history", e);
                }
            }
        }

        /// <summary>A snapshot of the entries, newest first.</summary>
        public IList<ThumbnailEntry> Entries()
        {
            lock (_lock) return _entries.ToList();
        }

        /// <summary>
        /// Remembers that a picture was just shown, making a thumbnail from the displayed bitmap.
        /// A picture seen before moves to the front. The oldest entries beyond capacity are removed.
        /// </summary>
        public void Record(string picturePath, Bitmap shown)
        {
            string fileName = FileNameFor(picturePath);
            using (Bitmap thumbnail = CreateThumbnail(shown))
            {
                lock (_lock)
                {
                    Directory.CreateDirectory(_directory);
                    thumbnail.Save(Path.Combine(_directory, fileName), ImageFormat.Jpeg);

                    _entries.RemoveAll(e => string.Equals(e.PicturePath, picturePath, StringComparison.OrdinalIgnoreCase));
                    _entries.Insert(0, new ThumbnailEntry(picturePath, _clock.Now, fileName));

                    TrimToCapacity();
                    SaveIndex();
                }
            }
        }

        /// <summary>Drops the oldest entries beyond capacity and deletes their files. Call under the lock.</summary>
        bool TrimToCapacity()
        {
            bool trimmed = false;
            while (_entries.Count > _capacity)
            {
                ThumbnailEntry oldest = _entries[_entries.Count - 1];
                _entries.RemoveAt(_entries.Count - 1);
                File.Delete(Path.Combine(_directory, oldest.FileName));
                trimmed = true;
            }
            return trimmed;
        }

        /// <summary>Reads a thumbnail into memory (the file is not left open).</summary>
        public Bitmap LoadThumbnail(ThumbnailEntry entry)
        {
            byte[] bytes = File.ReadAllBytes(Path.Combine(_directory, entry.FileName));
            using (var stream = new MemoryStream(bytes))
            using (Image image = Image.FromStream(stream))
            {
                return new Bitmap(image);
            }
        }

        /// <summary>A copy at most MaxThumbnailSize on its longest side.</summary>
        public static Bitmap CreateThumbnail(Bitmap source)
        {
            Rectangle fit = ImageFit.Fit(source.Size, new Size(MaxThumbnailSize, MaxThumbnailSize));
            var thumbnail = new Bitmap(fit.Width, fit.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(thumbnail))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(source, new Rectangle(Point.Empty, fit.Size));
            }
            return thumbnail;
        }

        void SaveIndex()
        {
            var lines = _entries.Select(e =>
                e.LastSeen.Ticks.ToString(CultureInfo.InvariantCulture) + "\t" + e.FileName + "\t" + e.PicturePath);
            string temp = IndexPath + ".tmp";
            File.WriteAllLines(temp, lines);
            if (File.Exists(IndexPath)) File.Replace(temp, IndexPath, null);
            else File.Move(temp, IndexPath);
        }

        static ThumbnailEntry ParseLine(string line)
        {
            // Tabs can't appear in Windows paths, so they're a safe separator.
            string[] parts = line.Split('\t');
            long ticks;
            if (parts.Length != 3 || !long.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) return null;
            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks) return null;
            if (string.IsNullOrWhiteSpace(parts[1]) || string.IsNullOrWhiteSpace(parts[2])) return null;
            if (parts[1].IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            return new ThumbnailEntry(parts[2], new DateTime(ticks), parts[1]);
        }

        /// <summary>A stable, case-insensitive file name per picture path.</summary>
        static string FileNameFor(string picturePath)
        {
            using (var sha = SHA1.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(picturePath.ToUpperInvariant()));
                return string.Concat(hash.Select(b => b.ToString("x2"))) + ".jpg";
            }
        }
    }
}
