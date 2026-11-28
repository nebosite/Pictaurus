using System;
using System.Collections.Generic;

namespace Pictaurus
{
    /// <summary>
    /// The pictures in one directory, kept sorted by file name so Up/Down browsing is stable
    /// no matter what order the background scan found them in. Thread-safe: scan threads add
    /// while the UI thread browses.
    /// </summary>
    internal class PictureFolder
    {
        static readonly IComparer<Picture> ByName =
            Comparer<Picture>.Create((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));

        readonly List<Picture> _pictures = new List<Picture>();
        readonly object _lock = new object();

        public PictureFolder(string folderName)
        {
            Name = folderName;
        }

        public string Name { get; private set; }

        public int Count
        {
            get { lock (_lock) return _pictures.Count; }
        }

        internal void AddPicture(Picture picture)
        {
            lock (_lock)
            {
                int index = _pictures.BinarySearch(picture, ByName);
                if (index < 0) _pictures.Insert(~index, picture);
                picture.Parent = this;
            }
        }

        /// <summary>The picture stepSize places before this one, stopping at the first.</summary>
        internal Picture GetPrev(Picture picture, int stepSize)
        {
            return Step(picture, -stepSize);
        }

        /// <summary>The picture stepSize places after this one, stopping at the last.</summary>
        internal Picture GetNext(Picture picture, int stepSize)
        {
            return Step(picture, stepSize);
        }

        Picture Step(Picture picture, int offset)
        {
            lock (_lock)
            {
                int index = _pictures.BinarySearch(picture, ByName);
                if (index < 0) return picture;
                long target = Math.Max(0, Math.Min(_pictures.Count - 1, (long)index + offset));
                return _pictures[(int)target];
            }
        }
    }
}
