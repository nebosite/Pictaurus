using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Pictaurus
{
    /// <summary>
    /// Loads picture files into upright, fully decoded bitmaps. The file is read into memory
    /// first, so it is never left locked, and a corrupt file fails here rather than later
    /// while drawing. Safe to call from a worker thread.
    /// </summary>
    internal static class ImageLoader
    {
        /// <summary>Loads the picture upright and scaled to fit the area (the size it will be shown at).</summary>
        public static Bitmap Load(string path, Size area)
        {
            PictureDetails ignored;
            return Load(path, area, out ignored);
        }

        /// <summary>
        /// As Load, and also reads the facts shown under the file name: date, GPS position, file
        /// size, full resolution and the stored description.
        /// </summary>
        public static Bitmap Load(string path, Size area, out PictureDetails details)
        {
            PictureDetails found = null;
            Bitmap bitmap = Decode(path, (source, rotation) =>
            {
                Size upright = ExifOrientation.SwapsDimensions(rotation)
                    ? new Size(source.Height, source.Width)
                    : source.Size;
                found = ReadDetails(path, source, upright);
                Rectangle fit = ImageFit.Fit(upright, area);
                if (fit.IsEmpty) throw new ArgumentException("Nothing to draw into: area is " + area);

                // Scale first, then rotate the small copy: much cheaper than rotating a full-size photo.
                Size scaled = ExifOrientation.SwapsDimensions(rotation) ? new Size(fit.Height, fit.Width) : fit.Size;
                var result = new Bitmap(scaled.Width, scaled.Height, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(result))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(source, new Rectangle(Point.Empty, scaled));
                }
                result.RotateFlip(rotation);
                return result;
            });
            details = found;
            return bitmap;
        }

        static PictureDetails ReadDetails(string path, Image source, Size upright)
        {
            var file = new FileInfo(path);
            DateTime? taken = ExifReader.DateTaken(source);
            bool canEdit = PhotoDescription.IsSupported(path);
            string description = null;
            if (canEdit)
            {
                try
                {
                    description = PhotoDescription.Read(path);
                }
                catch (Exception e) when (e is COMException || e is IOException || e is UnauthorizedAccessException
                    || e is ArgumentException)
                {
                    Log.Error("Can't read the description of " + path, e);
                    canEdit = false;
                }
            }
            return new PictureDetails(taken ?? file.LastWriteTime, taken.HasValue, ExifReader.Location(source),
                file.Length, upright, description, canEdit);
        }

        /// <summary>Loads the picture upright at full resolution (for copying to the clipboard).</summary>
        public static Bitmap LoadFullSize(string path)
        {
            return Decode(path, (source, rotation) =>
            {
                var result = new Bitmap(source);
                result.RotateFlip(rotation);
                return result;
            });
        }

        /// <summary>A red panel describing what went wrong, shown in place of a picture that won't load.</summary>
        public static Bitmap CreateErrorImage(string message, Size area)
        {
            var size = new Size(Math.Max(area.Width, 200), Math.Max(area.Height, 100));
            var bitmap = new Bitmap(size.Width, size.Height);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (var font = new Font("Courier New", 14, FontStyle.Bold))
            {
                g.Clear(Color.DarkRed);
                g.DrawString(message, font, Brushes.Yellow, new RectangleF(10, 10, size.Width - 20, size.Height - 20));
            }
            return bitmap;
        }

        static Bitmap Decode(string path, Func<Image, RotateFlipType, Bitmap> convert)
        {
            try
            {
                using (var stream = new MemoryStream(File.ReadAllBytes(path)))
                using (Image source = Image.FromStream(stream, false, true))
                {
                    RotateFlipType rotation = ExifOrientation.ToRotateFlip(ReadOrientation(source, path));
                    return convert(source, rotation);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException
                || e is OutOfMemoryException || e is ExternalException || e is NotSupportedException)
            {
                // GDI+ reports bad image data as ArgumentException or OutOfMemoryException.
                throw new ImageLoadException(path, e);
            }
        }

        static int ReadOrientation(Image image, string path)
        {
            try
            {
                return ExifOrientation.Read(image);
            }
            catch (Exception e) when (e is ArgumentException || e is ExternalException)
            {
                Log.Error("Ignoring unreadable EXIF orientation in " + path, e);
                return 1;
            }
        }
    }
}
