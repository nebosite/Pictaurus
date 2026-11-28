using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    /// <summary>The countdown shown on the Resume button, and the open-ended hold used by the thumbnail grid.</summary>
    [TestClass]
    public class PauseHoldTests
    {
        FakeClock _clock;
        PlaybackController _playback;

        [TestInitialize]
        public void Setup()
        {
            _clock = new FakeClock();
            _playback = new PlaybackController(_clock, TimeSpan.FromSeconds(5));
        }

        [TestMethod]
        public void RemainingPause_NullWhenRunning()
        {
            Assert.IsNull(_playback.RemainingPause);
        }

        [TestMethod]
        public void RemainingPause_CountsDownToZero()
        {
            _playback.OnUserInteraction();
            Assert.AreEqual(PlaybackController.SoftPause, _playback.RemainingPause);

            _clock.AdvanceSeconds(30);
            Assert.AreEqual(PlaybackController.SoftPause - TimeSpan.FromSeconds(30), _playback.RemainingPause);

            _clock.Advance(PlaybackController.SoftPause);
            Assert.AreEqual(TimeSpan.Zero, _playback.RemainingPause, "never negative");
        }

        [TestMethod]
        public void RemainingPause_StillPausedUntilItReachesZero()
        {
            _playback.OnUserNavigated();
            _clock.Advance(PlaybackController.DwellAfterNavigation - TimeSpan.FromMilliseconds(1));

            Assert.IsFalse(_playback.CheckAutoResume());
            Assert.IsTrue(_playback.RemainingPause > TimeSpan.Zero);
        }

        [TestMethod]
        public void HoldIndefinitely_NeverAutoResumes_AndHasNoCountdown()
        {
            _playback.HoldIndefinitely();
            _clock.Advance(TimeSpan.FromDays(3));

            Assert.IsFalse(_playback.CheckAutoResume());
            Assert.IsTrue(_playback.IsPaused);
            Assert.IsNull(_playback.RemainingPause);
        }

        [TestMethod]
        public void HoldIndefinitely_IgnoresClicksAndNavigationUntilReleased()
        {
            _playback.HoldIndefinitely();

            _playback.OnUserInteraction();
            _playback.OnUserNavigated();
            _clock.Advance(TimeSpan.FromHours(1));

            Assert.IsFalse(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void ReleaseHold_EntersInteractionModeFromNow()
        {
            _playback.HoldIndefinitely();
            _clock.AdvanceSeconds(600);

            _playback.ReleaseHold();

            Assert.IsTrue(_playback.IsPaused);
            Assert.AreEqual(PlaybackController.SoftPause, _playback.RemainingPause);
            _clock.Advance(PlaybackController.SoftPause);
            Assert.IsTrue(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void ResumeManually_EndsAHold()
        {
            _playback.HoldIndefinitely();

            _playback.ResumeManually();

            Assert.IsFalse(_playback.IsPaused);
        }

        [DataTestMethod]
        [DataRow(120.0, "02:00")]
        [DataRow(119.4, "02:00")]
        [DataRow(61.0, "01:01")]
        [DataRow(0.2, "00:01")]
        [DataRow(0.0, "00:00")]
        [DataRow(1800.0, "30:00")]
        public void CountdownText_RoundsUpToWholeSeconds(double seconds, string expected)
        {
            Assert.AreEqual(expected, CountdownText.Format(TimeSpan.FromSeconds(seconds)));
        }
    }
}
