using System;

namespace Pictaurus
{
    /// <summary>Something on screen that stays visible for a fixed time after it was last shown.</summary>
    internal class TimedVisibility
    {
        readonly IClock _clock;
        readonly TimeSpan _duration;
        DateTime? _shownAt;

        public TimedVisibility(IClock clock, TimeSpan duration)
        {
            _clock = clock;
            _duration = duration;
        }

        public bool IsVisible => _shownAt.HasValue && _clock.Now - _shownAt.Value < _duration;

        /// <summary>Show it (again) for the full duration from now.</summary>
        public void Show()
        {
            _shownAt = _clock.Now;
        }

        public void Hide()
        {
            _shownAt = null;
        }
    }
}
