using System;
using System.Drawing;

namespace Pictaurus
{
    /// <summary>What a background load produces: the screen-sized bitmap, and a thumbnail if it loaded.</summary>
    internal class LoadedPicture : IDisposable
    {
        public LoadedPicture(Bitmap screen, Bitmap thumbnail)
        {
            Screen = screen;
            Thumbnail = thumbnail;
        }

        public Bitmap Screen { get; private set; }

        /// <summary>Null when the picture failed to load (Screen is then the error panel).</summary>
        public Bitmap Thumbnail { get; private set; }

        public void Dispose()
        {
            Screen?.Dispose();
            Thumbnail?.Dispose();
        }
    }
}
