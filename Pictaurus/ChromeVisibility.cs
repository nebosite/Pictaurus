using System;

namespace Pictaurus
{
    /// <summary>
    /// Whether the on-screen extras (the X and ? buttons, and the file name with its details) are
    /// showing. They hide 10 seconds after the last interaction (a mouse move, click, tap, or
    /// key press), but never while a description is being typed.
    /// </summary>
    internal class ChromeVisibility
    {
        public static readonly TimeSpan DisappearTime = TimeSpan.FromSeconds(10);

        readonly TimedVisibility _timer;
        bool _editing;

        public ChromeVisibility(IClock clock)
        {
            _timer = new TimedVisibility(clock, DisappearTime);
        }

        public bool IsVisible => _editing || _timer.IsVisible;

        /// <summary>Show (again) and restart the 10 seconds.</summary>
        public void OnInteraction()
        {
            _timer.Show();
        }

        public void SetEditing(bool editing)
        {
            _editing = editing;
            _timer.Show(); // starting or finishing an edit counts as interaction
        }
    }
}
