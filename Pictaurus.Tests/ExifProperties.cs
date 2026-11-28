using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Serialization;
using System.Text;

namespace Pictaurus.Tests
{
    /// <summary>Builds EXIF property items for test images (PropertyItem has no public constructor).</summary>
    internal static class ExifProperties
    {
        public static void SetAscii(Image image, int id, string text)
        {
            byte[] value = Encoding.ASCII.GetBytes(text + "\0");
            image.SetPropertyItem(Make(id, 2, value));
        }

        /// <summary>Degrees, minutes, seconds as three EXIF rationals.</summary>
        public static void SetDms(Image image, int id, double degrees, double minutes, double seconds)
        {
            var value = new byte[24];
            WriteRational(value, 0, (uint)degrees, 1);
            WriteRational(value, 8, (uint)minutes, 1);
            WriteRational(value, 16, (uint)Math.Round(seconds * 100), 100);
            image.SetPropertyItem(Make(id, 5, value));
        }

        public static void SetGps(Image image, double latDeg, double latMin, double latSec, char latRef,
            double lonDeg, double lonMin, double lonSec, char lonRef)
        {
            SetAscii(image, 0x0001, latRef.ToString());
            SetDms(image, 0x0002, latDeg, latMin, latSec);
            SetAscii(image, 0x0003, lonRef.ToString());
            SetDms(image, 0x0004, lonDeg, lonMin, lonSec);
        }

        static void WriteRational(byte[] buffer, int offset, uint numerator, uint denominator)
        {
            BitConverter.GetBytes(numerator).CopyTo(buffer, offset);
            BitConverter.GetBytes(denominator).CopyTo(buffer, offset + 4);
        }

        static PropertyItem Make(int id, short type, byte[] value)
        {
            var item = (PropertyItem)FormatterServices.GetUninitializedObject(typeof(PropertyItem));
            item.Id = id;
            item.Type = type;
            item.Len = value.Length;
            item.Value = value;
            return item;
        }
    }
}
