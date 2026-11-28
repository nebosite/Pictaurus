using System;
using System.Drawing;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ThumbnailStoreTests
    {
        string _dir;
        FakeClock _clock;

        [TestInitialize]
        public void Setup()
        {
            _dir = Path.Combine(Path.GetTempPath(), "PictaurusThumbTests-" + Guid.NewGuid());
            _clock = new FakeClock();
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        ThumbnailStore NewStore(int capacity = ThumbnailStore.DefaultCapacity)
        {
            var store = new ThumbnailStore(_dir, _clock, capacity);
            store.Load();
            return store;
        }

        void Record(ThumbnailStore store, string path)
        {
            using (var picture = new Bitmap(800, 600))
            {
                store.Record(path, picture);
            }
            _clock.AdvanceSeconds(1);
        }

        [TestMethod]
        public void Record_ListsNewestFirst()
        {
            ThumbnailStore store = NewStore();
            Record(store, @"C:\Pics\a.jpg");
            Record(store, @"C:\Pics\b.jpg");

            CollectionAssert.AreEqual(new[] { @"C:\Pics\b.jpg", @"C:\Pics\a.jpg" },
                store.Entries().Select(e => e.PicturePath).ToArray());
        }

        [TestMethod]
        public void Record_SeenAgain_CollapsesToMostRecent()
        {
            ThumbnailStore store = NewStore();
            Record(store, @"C:\Pics\a.jpg");
            Record(store, @"C:\Pics\b.jpg");
            Record(store, @"c:\pics\A.JPG");

            var entries = store.Entries();
            Assert.AreEqual(2, entries.Count);
            Assert.IsTrue(string.Equals(@"C:\Pics\a.jpg", entries[0].PicturePath, StringComparison.OrdinalIgnoreCase));
        }

        [TestMethod]
        public void Record_BeyondCapacity_DropsOldestAndDeletesItsFile()
        {
            ThumbnailStore store = NewStore(capacity: 3);
            Record(store, @"C:\Pics\1.jpg");
            string oldestFile = Path.Combine(_dir, store.Entries().Single().FileName);
            Record(store, @"C:\Pics\2.jpg");
            Record(store, @"C:\Pics\3.jpg");
            Record(store, @"C:\Pics\4.jpg");

            CollectionAssert.AreEqual(new[] { @"C:\Pics\4.jpg", @"C:\Pics\3.jpg", @"C:\Pics\2.jpg" },
                store.Entries().Select(e => e.PicturePath).ToArray());
            Assert.IsFalse(File.Exists(oldestFile));
            Assert.AreEqual(3, Directory.GetFiles(_dir, "*.jpg").Length);
        }

        [TestMethod]
        public void Record_StoresSmallThumbnailKeepingAspect()
        {
            ThumbnailStore store = NewStore();
            Record(store, @"C:\Pics\a.jpg");

            using (Bitmap thumb = store.LoadThumbnail(store.Entries()[0]))
            {
                Assert.AreEqual(ThumbnailStore.MaxThumbnailSize, thumb.Width);
                Assert.AreEqual(ThumbnailStore.MaxThumbnailSize * 3 / 4, thumb.Height);
            }
        }

        [TestMethod]
        public void Entries_SurviveARestart()
        {
            ThumbnailStore first = NewStore();
            Record(first, @"C:\Pics\a.jpg");
            Record(first, @"C:\Pics\b.jpg");

            ThumbnailStore second = NewStore();

            CollectionAssert.AreEqual(new[] { @"C:\Pics\b.jpg", @"C:\Pics\a.jpg" },
                second.Entries().Select(e => e.PicturePath).ToArray());
            using (Bitmap thumb = second.LoadThumbnail(second.Entries()[0]))
            {
                Assert.IsNotNull(thumb);
            }
        }

        [TestMethod]
        public void Load_SkipsCorruptLinesAndEntriesWhoseFileIsGone()
        {
            ThumbnailStore first = NewStore();
            Record(first, @"C:\Pics\a.jpg");
            Record(first, @"C:\Pics\b.jpg");
            File.Delete(Path.Combine(_dir, first.Entries()[0].FileName));
            File.AppendAllText(Path.Combine(_dir, ThumbnailStore.IndexFileName), "garbage line\r\n\t\t\r\n");

            ThumbnailStore second = NewStore();

            CollectionAssert.AreEqual(new[] { @"C:\Pics\a.jpg" }, second.Entries().Select(e => e.PicturePath).ToArray());
        }

        [TestMethod]
        public void Load_MoreThanCapacityOnDisk_KeepsNewestAndDeletesTheRest()
        {
            ThumbnailStore big = NewStore(capacity: 5);
            for (int i = 1; i <= 5; i++) Record(big, $@"C:\Pics\{i}.jpg");

            ThumbnailStore smaller = NewStore(capacity: 3);

            CollectionAssert.AreEqual(new[] { @"C:\Pics\5.jpg", @"C:\Pics\4.jpg", @"C:\Pics\3.jpg" },
                smaller.Entries().Select(e => e.PicturePath).ToArray());
            Assert.AreEqual(3, Directory.GetFiles(_dir, "*.jpg").Length);
        }

        [TestMethod]
        public void DefaultCapacity_Is200()
        {
            Assert.AreEqual(200, ThumbnailStore.DefaultCapacity);
        }

        [TestMethod]
        public void Load_NoDirectoryYet_IsEmpty()
        {
            Assert.AreEqual(0, NewStore().Entries().Count);
        }

        [TestMethod]
        public void LoadThumbnail_DoesNotLockTheFile()
        {
            ThumbnailStore store = NewStore();
            Record(store, @"C:\Pics\a.jpg");
            ThumbnailEntry entry = store.Entries()[0];

            using (store.LoadThumbnail(entry))
            {
                File.Delete(Path.Combine(_dir, entry.FileName));
            }
        }
    }
}
