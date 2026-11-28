using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    [TestClass]
    public class TimedVisibilityTests
    {
        FakeClock _clock;
        TimedVisibility _visibility;

        [TestInitialize]
        public void Setup()
        {
            _clock = new FakeClock();
            _visibility = new TimedVisibility(_clock, TimeSpan.FromSeconds(15));
        }

        [TestMethod]
        public void StartsHidden()
        {
            Assert.IsFalse(_visibility.IsVisible);
        }

        [TestMethod]
        public void Show_StaysVisibleFor15SecondsThenHides()
        {
            _visibility.Show();

            _clock.AdvanceSeconds(14.9);
            Assert.IsTrue(_visibility.IsVisible);
            _clock.AdvanceSeconds(0.2);
            Assert.IsFalse(_visibility.IsVisible);
        }

        [TestMethod]
        public void Show_AgainRestartsThe15Seconds()
        {
            _visibility.Show();
            _clock.AdvanceSeconds(10);

            _visibility.Show();
            _clock.AdvanceSeconds(10);

            Assert.IsTrue(_visibility.IsVisible);
        }

        [TestMethod]
        public void Hide_HidesImmediately()
        {
            _visibility.Show();

            _visibility.Hide();

            Assert.IsFalse(_visibility.IsVisible);
        }
    }
}
