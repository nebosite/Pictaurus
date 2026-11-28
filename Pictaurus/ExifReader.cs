using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Pictaurus
{
    /// <summary>Reads the date taken and GPS position from an image's EXIF properties.</summary>
    internal static class ExifReader
    {
        const int DateTimeOriginal = 0x9003;
        const int DateTimeDigitized = 0x9004;
        const int DateTime = 0x0132;
        const int GpsLatitudeRef = 0x0001;
        const int GpsLatitude = 0x0002;
        const int GpsLongitudeRef = 0x0003;
        const int GpsLongitude = 0x0004;

        /// <summary>When the camera took the picture, or null if the file doesn't say.</summary>
        public static DateTime? DateTaken(Image image)
        {
            foreach (int id in new[] { DateTimeOriginal, DateTimeDigitized, DateTime })
            {
                string text = Ascii(image, id);
                System.DateTime value;
                if (text != null && System.DateTime.TryParseExact(text.Trim(), "yyyy:MM:dd HH:mm:ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                {
                    return value;
                }
            }
            return null;
        }

        /// <summary>The GPS position, or null if the picture has none (or it's unreadable).</summary>
        public static GpsPosition Location(Image image)
        {
            double? latitude = Degrees(image, GpsLatitude, GpsLatitudeRef, "S");
            double? longitude = Degrees(image, GpsLongitude, GpsLongitudeRef, "W");
            if (latitude == null || longitude == null) return null;
            if (Math.Abs(latitude.Value) > 90 || Math.Abs(longitude.Value) > 180) return null;
            return new GpsPosition(latitude.Value, longitude.Value);
        }

        static double? Degrees(Image image, int valueId, int refId, string negativeRef)
        {
            byte[] value = Raw(image, valueId);
            if (value == null || value.Length < 24) return null;

            double degrees = 0;
            double scale = 1;
            for (int i = 0; i < 3; i++)
            {
                uint numerator = BitConverter.ToUInt32(value, i * 8);
                uint denominator = BitConverter.ToUInt32(value, i * 8 + 4);
                if (denominator == 0) return null;
                degrees += (double)numerator / denominator / scale;
                scale *= 60;
            }

            string hemisphere = Ascii(image, refId);
            return string.Equals(hemisphere?.Trim(), negativeRef, StringComparison.OrdinalIgnoreCase) ? -degrees : degrees;
        }

        static string Ascii(Image image, int id)
        {
            byte[] value = Raw(image, id);
            return value == null ? null : Encoding.ASCII.GetString(value).TrimEnd('\0');
        }

        static byte[] Raw(Image image, int id)
        {
            try
            {
                return image.PropertyIdList.Contains(id) ? image.GetPropertyItem(id).Value : null;
            }
            catch (Exception e) when (e is ArgumentException || e is ExternalException)
            {
                return null; // a damaged tag shouldn't stop the picture from showing
            }
        }
    }
}
