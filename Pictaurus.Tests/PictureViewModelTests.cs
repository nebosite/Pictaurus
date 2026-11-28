using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    [TestClass]
    public class PictureViewModelTests
    {
        [TestMethod]
        public void GoForward_EmptyRepository_DoesNotThrowAndKeepsCurrentNull()
        {
            var viewModel = new PictureViewModel(new FakePictureSource(), null);

            viewModel.GoForward(1);
            viewModel.GoForward(1);

            Assert.IsNull(viewModel.CurrentPicture);
        }

        [TestMethod]
        public void GoForward_AfterRepositoryFillsUp_ShowsNewPicture()
        {
            var source = new FakePictureSource();
            var viewModel = new PictureViewModel(source, null);
            viewModel.GoForward(1);

            source.WithRandom("a.jpg");
            viewModel.GoForward(1);

            Assert.AreEqual(@"C:\Pics\a.jpg", viewModel.CurrentPicture.Name);
        }

        [TestMethod]
        public void GoForward_PastEnd_AddsRandomPicture_GoBackReturnsThroughHistory()
        {
            var viewModel = new PictureViewModel(new FakePictureSource().WithRandom("a.jpg", "b.jpg", "c.jpg"), null);
            viewModel.GoForward(1);
            viewModel.GoForward(1);
            viewModel.GoForward(1);

            viewModel.GoBack(1);
            Assert.AreEqual(@"C:\Pics\b.jpg", viewModel.CurrentPicture.Name);

            viewModel.GoForward(1);
            Assert.AreEqual(@"C:\Pics\c.jpg", viewModel.CurrentPicture.Name);
        }

        [TestMethod]
        public void GoBack_ClampsAtStartOfHistory()
        {
            var viewModel = new PictureViewModel(new FakePictureSource().WithRandom("a.jpg", "b.jpg"), null);
            viewModel.GoForward(1);
            viewModel.GoForward(1);

            viewModel.GoBack(10);

            Assert.AreEqual(@"C:\Pics\a.jpg", viewModel.CurrentPicture.Name);
        }

        [TestMethod]
        public void GoBack_EmptyHistory_DoesNotThrow()
        {
            var viewModel = new PictureViewModel(new FakePictureSource(), null);

            viewModel.GoBack(1);

            Assert.IsNull(viewModel.CurrentPicture);
        }

        [TestMethod]
        public void GoForward_HugeStep_AddsOnePictureAndDoesNotOverflow()
        {
            var viewModel = new PictureViewModel(new FakePictureSource().WithRandom("a.jpg", "b.jpg"), null);
            viewModel.GoForward(1);

            viewModel.GoForward(int.MaxValue);

            Assert.AreEqual(@"C:\Pics\b.jpg", viewModel.CurrentPicture.Name);
        }

        [TestMethod]
        public void GoUpAndGoDown_EmptyHistory_DoNotThrow()
        {
            var viewModel = new PictureViewModel(new FakePictureSource(), null);

            viewModel.GoUp(1);
            viewModel.GoDown(1);

            Assert.IsNull(viewModel.CurrentPicture);
        }

        [TestMethod]
        public void GoDown_BrowsesFolderWithoutRewritingHistory()
        {
            var source = new FakePictureSource();
            source.Create("b.jpg");
            source.Create("c.jpg");
            source.WithRandom("a.jpg");
            var viewModel = new PictureViewModel(source, null);
            viewModel.GoForward(1);

            viewModel.GoDown(1);
            Assert.AreEqual(@"C:\Pics\b.jpg", viewModel.CurrentPicture.Name);
            viewModel.GoDown(1);
            Assert.AreEqual(@"C:\Pics\c.jpg", viewModel.CurrentPicture.Name);

            CollectionAssert.AreEqual(new[] { @"C:\Pics\a.jpg" }, viewModel.RecentNames().ToArray(),
                "Up/Down must not change history");
        }

        [TestMethod]
        public void GoBack_AfterGoUp_ReturnsToHistoryEntry()
        {
            var source = new FakePictureSource();
            source.Create("a.jpg");
            source.WithRandom("m.jpg", "z.jpg");
            var viewModel = new PictureViewModel(source, null);
            viewModel.GoForward(1);
            viewModel.GoForward(1);

            viewModel.GoUp(1);
            Assert.AreEqual(@"C:\Pics\m.jpg", viewModel.CurrentPicture.Name);

            viewModel.GoBack(0);
            Assert.AreEqual(@"C:\Pics\z.jpg", viewModel.CurrentPicture.Name);
        }

        [TestMethod]
        public void JumpTo_AppendsToHistoryAndMovesCursorToTheEnd()
        {
            var source = new FakePictureSource().WithRandom("a.jpg", "b.jpg", "c.jpg");
            source.Create("chosen.jpg");
            var viewModel = new PictureViewModel(source, null);
            viewModel.GoForward(1);
            viewModel.GoForward(1);
            viewModel.GoForward(1);
            viewModel.GoBack(2); // cursor in the middle of the history, on a.jpg

            Assert.IsTrue(viewModel.JumpTo(@"C:\Pics\chosen.jpg"));

            Assert.AreEqual(@"C:\Pics\chosen.jpg", viewModel.CurrentPicture.Name);
            CollectionAssert.AreEqual(
                new[] { @"C:\Pics\a.jpg", @"C:\Pics\b.jpg", @"C:\Pics\c.jpg", @"C:\Pics\chosen.jpg" },
                viewModel.RecentNames().ToArray(), "nothing reordered or dropped");
            viewModel.GoBack(1);
            Assert.AreEqual(@"C:\Pics\c.jpg", viewModel.CurrentPicture.Name);
        }

        [TestMethod]
        public void JumpTo_MissingFile_ReturnsFalseAndChangesNothing()
        {
            var viewModel = new PictureViewModel(new FakePictureSource().WithRandom("a.jpg"), null);
            viewModel.GoForward(1);

            Assert.IsFalse(viewModel.JumpTo(@"C:\Gone\x.jpg"));

            Assert.AreEqual(@"C:\Pics\a.jpg", viewModel.CurrentPicture.Name);
            Assert.AreEqual(1, viewModel.RecentNames().Count);
        }

        [TestMethod]
        public void Constructor_RestoresRecentPictures_SkippingMissingFiles()
        {
            var source = new FakePictureSource();
            source.Create("a.jpg");
            source.Create("c.jpg");

            var viewModel = new PictureViewModel(source, new[] { @"C:\Pics\a.jpg", @"C:\Old\gone.jpg", @"C:\Pics\c.jpg" });

            Assert.AreEqual(@"C:\Pics\c.jpg", viewModel.CurrentPicture.Name);
            CollectionAssert.AreEqual(new[] { @"C:\Pics\a.jpg", @"C:\Pics\c.jpg" }, viewModel.RecentNames().ToArray());
        }

        [TestMethod]
        public void RecentNames_KeepsOnlyTheLast30_OldestFirst()
        {
            var source = new FakePictureSource();
            string[] names = Enumerable.Range(0, 40).Select(i => $"p{i:D2}.jpg").ToArray();
            source.WithRandom(names);
            var viewModel = new PictureViewModel(source, null);
            for (int i = 0; i < 40; i++) viewModel.GoForward(1);

            var recent = viewModel.RecentNames();

            Assert.AreEqual(PictureViewModel.RecentPicturesToKeep, recent.Count);
            Assert.AreEqual(@"C:\Pics\p10.jpg", recent.First());
            Assert.AreEqual(@"C:\Pics\p39.jpg", recent.Last());
        }
    }
}
