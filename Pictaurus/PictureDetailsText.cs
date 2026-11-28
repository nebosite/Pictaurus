using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Pictaurus
{
    /// <summary>Turns PictureDetails into the labelled lines drawn under the file name.</summary>
    internal static class PictureDetailsText
    {
        /// <summary>Date, location, size and resolution, in display order. (The description is drawn separately: it's editable.)</summary>
        public static IList<KeyValuePair<string, string>> Lines(PictureDetails details, CultureInfo culture)
        {
            return new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>(details.DateIsFromCamera ? "Taken" : "File date", details.Date.ToString("f", culture)),
                new KeyValuePair<string, string>("Location", Location(details.Location, culture)),
                new KeyValuePair<string, string>("Size", FileSize(details.FileSize, culture)),
                new KeyValuePair<string, string>("Resolution", Resolution(details.Resolution, culture)),
            };
        }

        public static string FileSize(long bytes, CultureInfo culture)
        {
            if (bytes < 1024) return bytes.ToString("N0", culture) + " bytes";
            string[] units = { "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unit = -1;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }
            return size.ToString("0.#", culture) + " " + units[unit];
        }

        public static string Resolution(Size size, CultureInfo culture)
        {
            double megapixels = (double)size.Width * size.Height / 1000000;
            return string.Format(culture, "{0:N0} × {1:N0}  ({2:0.0} MP)", size.Width, size.Height, megapixels);
        }

        public static string Location(GpsPosition position, CultureInfo culture)
        {
            if (position == null) return "Unknown";
            return string.Format(culture, "{0:0.#####}° {1}, {2:0.#####}° {3}",
                Math.Abs(position.Latitude), position.Latitude < 0 ? "S" : "N",
                Math.Abs(position.Longitude), position.Longitude < 0 ? "W" : "E");
        }
    }
}
