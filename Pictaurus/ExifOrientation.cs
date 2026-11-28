using System;
using System.Drawing;
using System.Linq;

namespace Pictaurus
{
    /// <summary>
    /// The EXIF Orientation tag (0x0112) says how the camera was held. Values 1-8 map to the
    /// rotation/flip needed to show the picture upright.
    /// </summary>
    internal static class ExifOrientation
    {
        public const int PropertyId = 0x0112;

        public static RotateFlipType ToRotateFlip(int orientation)
        {
            switch (orientation)
            {
                case 2: return RotateFlipType.RotateNoneFlipX;
                case 3: return RotateFlipType.Rotate180FlipNone;
                case 4: return RotateFlipType.Rotate180FlipX;
                case 5: return RotateFlipType.Rotate90FlipX;
                case 6: return RotateFlipType.Rotate90FlipNone;
                case 7: return RotateFlipType.Rotate270FlipX;
                case 8: return RotateFlipType.Rotate270FlipNone;
                default: return RotateFlipType.RotateNoneFlipNone;
            }
        }

        /// <summary>True when the rotation turns the picture on its side (width and height swap).</summary>
        public static bool SwapsDimensions(RotateFlipType rotation)
        {
            return rotation == RotateFlipType.Rotate90FlipNone || rotation == RotateFlipType.Rotate90FlipX
                || rotation == RotateFlipType.Rotate270FlipNone || rotation == RotateFlipType.Rotate270FlipX;
        }

        /// <summary>The image's orientation value, or 1 (upright) if it has none or it can't be read.</summary>
        public static int Read(Image image)
        {
            if (!image.PropertyIdList.Contains(PropertyId)) return 1;
            byte[] value = image.GetPropertyItem(PropertyId).Value;
            return value != null && value.Length >= 2 ? BitConverter.ToUInt16(value, 0) : 1;
        }
    }
}
