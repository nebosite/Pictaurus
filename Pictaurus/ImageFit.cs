using System;
using System.Drawing;

namespace Pictaurus
{
    /// <summary>Layout maths for showing a picture as large as possible inside an area.</summary>
    internal static class ImageFit
    {
        /// <summary>
        /// The largest rectangle with the image's aspect ratio that fits in the area, centred.
        /// Each side is at least 1 pixel. Returns Rectangle.Empty if either size is zero.
        /// </summary>
        public static Rectangle Fit(Size image, Size area)
        {
            if (image.Width <= 0 || image.Height <= 0 || area.Width <= 0 || area.Height <= 0) return Rectangle.Empty;

            double scale = Math.Min((double)area.Width / image.Width, (double)area.Height / image.Height);
            int width = Math.Max(1, (int)(image.Width * scale));
            int height = Math.Max(1, (int)(image.Height * scale));
            return new Rectangle((area.Width - width) / 2, (area.Height - height) / 2, width, height);
        }
    }
}
