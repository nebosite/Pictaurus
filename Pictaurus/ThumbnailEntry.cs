using System;

namespace Pictaurus
{
    /// <summary>One remembered picture: where it is, when it was last shown, and its thumbnail file.</summary>
    internal class ThumbnailEntry
    {
        public ThumbnailEntry(string picturePath, DateTime lastSeen, string fileName)
        {
            PicturePath = picturePath;
            LastSeen = lastSeen;
            FileName = fileName;
        }

        public string PicturePath { get; private set; }
        public DateTime LastSeen { get; private set; }

        /// <summary>The thumbnail's file name inside the store's directory.</summary>
        public string FileName { get; private set; }
    }
}
