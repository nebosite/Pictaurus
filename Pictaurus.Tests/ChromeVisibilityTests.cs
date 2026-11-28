using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    /// <summary>When the X/? buttons and the picture details show and hide.</summary>
    [TestClass]
    public class ChromeVisibilityTests
    {
        FakeClock _clock;
        ChromeVisibility _chrome;

        [TestInitialize]
        public void Setup()
        {
            _clock = new FakeClock();
            _chrome = new ChromeVisibility(_clock);
        }

        [TestMethod]
        public void HidesTenSecondsAfterTheLastInteraction()
        {
            _chrome.OnInteraction();

            _clock.AdvanceSeconds(9.9);
            Assert.IsTrue(_chrome.IsVisible);
            _clock.AdvanceSeconds(0.2);
            Assert.IsFalse(_chrome.IsVisible);
        }

        [TestMethod]
        public void EachInteractionRestartsTheTenSeconds()
        {
            _chrome.OnInteraction();
            _clock.AdvanceSeconds(8);
            _chrome.OnInteraction(); // a click or a key press

            _clock.AdvanceSeconds(8);

            Assert.IsTrue(_chrome.IsVisible);
        }

        [TestMethod]
        public void StaysVisibleWhileEditingEvenWithoutTyping()
        {
            _chrome.OnInteraction();
            _chrome.SetEditing(true);

            _clock.AdvanceSeconds(60);

            Assert.IsTrue(_chrome.IsVisible);
        }

        [TestMethod]
        public void AfterEditingEnds_TenSecondsCountFromThen()
        {
            _chrome.SetEditing(true);
            _clock.AdvanceSeconds(60);

            _chrome.SetEditing(false);

            _clock.AdvanceSeconds(9.9);
            Assert.IsTrue(_chrome.IsVisible);
            _clock.AdvanceSeconds(0.2);
            Assert.IsFalse(_chrome.IsVisible);
        }

        [TestMethod]
        public void HiddenBeforeAnyInteraction()
        {
            Assert.IsFalse(_chrome.IsVisible);
        }

        [TestMethod]
        public void DisappearTimeIsTenSeconds()
        {
            Assert.AreEqual(TimeSpan.FromSeconds(10), ChromeVisibility.DisappearTime);
        }
    }
}
