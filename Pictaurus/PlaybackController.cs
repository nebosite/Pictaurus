using System;

namespace Pictaurus
{
    /// <summary>
    /// Decides when the slideshow advances and when it is paused. Pure logic with no UI,
    /// so every timing rule is unit tested.
    /// </summary>
    internal class PlaybackController
    {
        /// <summary>How long a picture you navigated to stays up before the slideshow resumes.</summary>
        public static readonly TimeSpan DwellAfterNavigation = TimeSpan.FromSeconds(8);
        public static readonly TimeSpan SoftPause = TimeSpan.FromMinutes(2);
        /// <summary>Capped so a still image doesn't sit on an OLED screen for hours.</summary>
        public static readonly TimeSpan HardPause = TimeSpan.FromMinutes(30);

        readonly IClock _clock;
        readonly TimeSpan _advanceInterval;
        DateTime _nextAdvance;
        DateTime _resumeAt;
        TimeSpan _pauseLength = DwellAfterNavigation;

        public PlaybackController(IClock clock, TimeSpan advanceInterval)
        {
            _clock = clock;
            _advanceInterval = advanceInterval;
            _nextAdvance = clock.Now + advanceInterval;
        }

        public bool IsPaused { get; private set; }

        /// <summary>True when the slideshow should show the next picture now.</summary>
        public bool IsAdvanceDue => !IsPaused && _clock.Now >= _nextAdvance;

        /// <summary>Make the next advance happen right away (used to fill every screen at startup).</summary>
        public void AdvanceImmediately()
        {
            _nextAdvance = DateTime.MinValue;
        }

        /// <summary>Call after a picture was shown, to schedule the next one.</summary>
        public void OnAdvanced()
        {
            _nextAdvance = _clock.Now + _advanceInterval;
        }

        /// <summary>
        /// The user moved to a picture by hand. A running slideshow pauses briefly so they can
        /// look at it. An existing pause is extended by its own length.
        /// </summary>
        public void OnUserNavigated()
        {
            if (IsPaused) _resumeAt = _clock.Now + _pauseLength;
            else PauseFor(DwellAfterNavigation);
        }

        /// <summary>
        /// A click or tap: enter interaction mode (a soft pause, so the Resume and Close buttons
        /// stay up long enough to use). An existing pause is extended by its own length.
        /// </summary>
        public void OnUserInteraction()
        {
            if (IsPaused) _resumeAt = _clock.Now + _pauseLength;
            else PauseFor(SoftPause);
        }

        /// <summary>Space (soft) or P (hard) toggles between paused and running.</summary>
        public void TogglePause(bool hard)
        {
            if (IsPaused) ResumeManually();
            else PauseFor(hard ? HardPause : SoftPause);
        }

        /// <summary>The user asked to resume. The current picture gets a full interval before the next one.</summary>
        public void ResumeManually()
        {
            EndPause();
            _nextAdvance = _clock.Now + _advanceInterval;
        }

        /// <summary>
        /// Ends a pause whose time is up. Returns true if it did. The picture has already been
        /// shown for the whole pause, so the next advance is due immediately.
        /// </summary>
        public bool CheckAutoResume()
        {
            if (!IsPaused || _clock.Now < _resumeAt) return false;
            EndPause();
            _nextAdvance = _clock.Now;
            return true;
        }

        void PauseFor(TimeSpan length)
        {
            IsPaused = true;
            _pauseLength = length;
            _resumeAt = _clock.Now + length;
        }

        void EndPause()
        {
            IsPaused = false;
            _pauseLength = DwellAfterNavigation;
        }
    }
}
