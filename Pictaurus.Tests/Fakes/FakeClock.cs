using System;

namespace Pictaurus.Tests.Fakes
{
    internal class FakeClock : IClock
    {
        public DateTime Now { get; set; } = new DateTime(2026, 1, 1, 12, 0, 0);

        public void Advance(TimeSpan by)
        {
            Now += by;
        }

        public void AdvanceSeconds(double seconds)
        {
            Now += TimeSpan.FromSeconds(seconds);
        }
    }
}
