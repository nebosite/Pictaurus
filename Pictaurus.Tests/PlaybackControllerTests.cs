using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    [TestClass]
    public class PlaybackControllerTests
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
        public void IsAdvanceDue_BeforeAndAfterInterval()
        {
            _clock.AdvanceSeconds(4.9);
            Assert.IsFalse(_playback.IsAdvanceDue);
            _clock.AdvanceSeconds(0.2);
            Assert.IsTrue(_playback.IsAdvanceDue);
        }

        [TestMethod]
        public void OnAdvanced_SchedulesNextAdvanceOneIntervalLater()
        {
            _playback.AdvanceImmediately();
            Assert.IsTrue(_playback.IsAdvanceDue);

            _playback.OnAdvanced();

            Assert.IsFalse(_playback.IsAdvanceDue);
            _clock.AdvanceSeconds(5);
            Assert.IsTrue(_playback.IsAdvanceDue);
        }

        [TestMethod]
        public void OnUserNavigated_PausesLikeSpaceThenAutoResumesAndAdvances()
        {
            _playback.OnUserNavigated();
            Assert.IsTrue(_playback.IsPaused);

            _clock.Advance(PlaybackController.SoftPause - TimeSpan.FromSeconds(0.1));
            Assert.IsFalse(_playback.CheckAutoResume());

            _clock.AdvanceSeconds(0.2);
            Assert.IsTrue(_playback.CheckAutoResume());
            Assert.IsFalse(_playback.IsPaused);
            Assert.IsTrue(_playback.IsAdvanceDue, "picture was shown for the whole pause, so advance right away");
        }

        [TestMethod]
        public void TogglePause_Soft_LastsTwoMinutes()
        {
            _playback.TogglePause(hard: false);

            _clock.Advance(PlaybackController.SoftPause - TimeSpan.FromSeconds(1));
            Assert.IsFalse(_playback.CheckAutoResume());
            _clock.AdvanceSeconds(2);
            Assert.IsTrue(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void TogglePause_Hard_LastsHardPauseLength()
        {
            _playback.TogglePause(hard: true);

            _clock.Advance(PlaybackController.HardPause - TimeSpan.FromSeconds(1));
            Assert.IsFalse(_playback.CheckAutoResume());
            _clock.AdvanceSeconds(2);
            Assert.IsTrue(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void AutoResume_AfterSoftPause_NextNavigationPausesForTwoMinutes()
        {
            // The pause length must not carry over oddly from a pause that timed out.
            _playback.TogglePause(hard: false);
            _clock.Advance(PlaybackController.SoftPause + TimeSpan.FromSeconds(1));
            Assert.IsTrue(_playback.CheckAutoResume());

            _playback.OnUserNavigated();
            _clock.Advance(PlaybackController.SoftPause + TimeSpan.FromSeconds(1));

            Assert.IsTrue(_playback.CheckAutoResume(), "navigating after an auto-resume pauses for the usual two minutes");
        }

        [TestMethod]
        public void AutoResume_AfterHardPause_NextNavigationPausesForTwoMinutes()
        {
            _playback.TogglePause(hard: true);
            _clock.Advance(PlaybackController.HardPause + TimeSpan.FromSeconds(1));
            Assert.IsTrue(_playback.CheckAutoResume());

            _playback.OnUserNavigated();
            _clock.Advance(PlaybackController.SoftPause + TimeSpan.FromSeconds(1));

            Assert.IsTrue(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void PauseLength_IsMeasuredFromWhenThePauseBegan()
        {
            // Regression: a pause started long after the last navigation used to end early.
            _clock.AdvanceSeconds(100);
            _playback.TogglePause(hard: false);

            _clock.Advance(PlaybackController.SoftPause - TimeSpan.FromSeconds(1));

            Assert.IsFalse(_playback.CheckAutoResume());
            Assert.IsTrue(_playback.IsPaused);
        }

        [TestMethod]
        public void OnUserNavigated_WhilePaused_ExtendsThatPause()
        {
            _playback.TogglePause(hard: false);
            _clock.AdvanceSeconds(100);

            _playback.OnUserNavigated();
            _clock.AdvanceSeconds(100);

            Assert.IsFalse(_playback.CheckAutoResume(), "the soft pause restarts from the navigation");
        }

        [TestMethod]
        public void TogglePause_WhilePaused_ResumesWithFullIntervalBeforeNextAdvance()
        {
            _playback.TogglePause(hard: false);
            _clock.AdvanceSeconds(30);

            _playback.TogglePause(hard: false);

            Assert.IsFalse(_playback.IsPaused);
            Assert.IsFalse(_playback.IsAdvanceDue, "a manual resume must not flip the picture immediately");
            _clock.AdvanceSeconds(5);
            Assert.IsTrue(_playback.IsAdvanceDue);
        }

        [TestMethod]
        public void ResumeManually_ResetsPauseLength()
        {
            _playback.TogglePause(hard: true);
            _playback.ResumeManually();

            _playback.OnUserNavigated();
            _clock.Advance(PlaybackController.SoftPause + TimeSpan.FromSeconds(1));

            Assert.IsTrue(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void OnUserInteraction_EntersSoftPause()
        {
            _playback.OnUserInteraction();

            Assert.IsTrue(_playback.IsPaused);
            _clock.Advance(PlaybackController.SoftPause - TimeSpan.FromSeconds(1));
            Assert.IsFalse(_playback.CheckAutoResume(), "buttons must stay up long enough to tap");
            _clock.AdvanceSeconds(2);
            Assert.IsTrue(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void OnUserInteraction_WhilePaused_ExtendsPause()
        {
            _playback.OnUserInteraction();
            _clock.AdvanceSeconds(100);

            _playback.OnUserInteraction();
            _clock.AdvanceSeconds(100);

            Assert.IsFalse(_playback.CheckAutoResume());
        }

        [TestMethod]
        public void HardPause_IsCappedAtThirtyMinutes()
        {
            Assert.AreEqual(TimeSpan.FromMinutes(30), PlaybackController.HardPause);
        }

        [TestMethod]
        public void IsAdvanceDue_FalseWhilePaused()
        {
            _playback.AdvanceImmediately();
            _playback.TogglePause(hard: false);

            Assert.IsFalse(_playback.IsAdvanceDue);
        }
    }
}
