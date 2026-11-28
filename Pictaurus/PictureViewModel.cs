using System;
using System.Collections.Generic;
using System.Linq;

namespace Pictaurus
{
    /// <summary>
    /// Navigation state. Left/Right walk the history of pictures shown (Right past the end picks
    /// a new random picture). Up/Down browse within the current picture's folder and don't change
    /// the history.
    /// </summary>
    internal class PictureViewModel
    {
        public const int RecentPicturesToKeep = 30;

        readonly IPictureSource _source;
        readonly List<Picture> _history = new List<Picture>();
        int _pointer = -1;

        public PictureViewModel(IPictureSource source, IEnumerable<string> recentNames)
        {
            _source = source;
            foreach (string name in recentNames ?? Enumerable.Empty<string>())
            {
                Picture picture = source.AddKnownFile(name);
                if (picture != null) _history.Add(picture);
            }

            _pointer = _history.Count - 1;
            if (_pointer >= 0) CurrentPicture = _history[_pointer];
        }

        public Picture CurrentPicture { get; private set; }

        internal void GoBack(int steps)
        {
            if (_history.Count == 0) return;
            _pointer = Math.Max(0, _pointer - steps);
            CurrentPicture = _history[_pointer];
        }

        internal void GoForward(int steps)
        {
            long target = (long)_pointer + steps;
            if (target >= _history.Count)
            {
                Picture next = _source.GetRandomPicture();
                if (next != null) _history.Add(next);
                target = _history.Count - 1;
            }

            _pointer = (int)target;
            CurrentPicture = _pointer >= 0 ? _history[_pointer] : null;
        }

        internal void GoUp(int steps)
        {
            if (CurrentPicture?.Parent == null) return;
            CurrentPicture = CurrentPicture.Parent.GetPrev(CurrentPicture, steps);
        }

        internal void GoDown(int steps)
        {
            if (CurrentPicture?.Parent == null) return;
            CurrentPicture = CurrentPicture.Parent.GetNext(CurrentPicture, steps);
        }

        /// <summary>
        /// Shows a picture chosen by the user (from the thumbnail grid): it is appended to the
        /// history and the cursor moves to it. Returns false if the file no longer exists.
        /// </summary>
        internal bool JumpTo(string path)
        {
            Picture picture = _source.AddKnownFile(path);
            if (picture == null) return false;

            _history.Add(picture);
            _pointer = _history.Count - 1;
            CurrentPicture = picture;
            return true;
        }

        /// <summary>The most recent history entries, oldest first, for saving between runs.</summary>
        public IList<string> RecentNames()
        {
            return _history.Skip(Math.Max(0, _history.Count - RecentPicturesToKeep)).Select(p => p.Name).ToList();
        }
    }
}
