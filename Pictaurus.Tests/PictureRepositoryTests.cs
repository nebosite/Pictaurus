using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pictaurus.Tests.Fakes;

namespace Pictaurus.Tests
{
    [TestClass]
    public class PictureRepositoryTests
    {
        string _originalLogPath;

        [TestInitialize]
        public void Setup()
        {
            _originalLogPath = Log.FilePath;
            Log.FilePath = Path.Combine(Path.GetTempPath(), "PictaurusRepoTests-" + Guid.NewGuid(), "log.txt");
        }

        [TestCleanup]
        public void Cleanup()
        {
            string dir = Path.GetDirectoryName(Log.FilePath);
            Log.FilePath = _originalLogPath;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [TestMethod]
        public void Scan_AddsSupportedExtensionsOnly_CaseInsensitive()
        {
            var fs = new FakeFileSystem()
                .AddFile(@"C:\Pics\a.JPG")
                .AddFile(@"C:\Pics\b.png")
                .AddFile(@"C:\Pics\notes.txt")
                .AddFile(@"C:\Pics\movie.mp4");
            var repository = new PictureRepository(fs);

            repository.Scan(@"C:\Pics");

            Assert.AreEqual(2, repository.Count);
        }

        [TestMethod]
        public void Scan_AcceptsGdiPlusFormats_ButNotHeicOrWebp()
        {
            var fs = new FakeFileSystem();
            foreach (string ext in new[] { "jpg", "jpeg", "jpe", "png", "bmp", "gif", "tif", "tiff", "heic", "webp" })
            {
                fs.AddFile(@"C:\Pics\photo." + ext);
            }
            var repository = new PictureRepository(fs);

            repository.Scan(@"C:\Pics");

            Assert.AreEqual(8, repository.Count);
        }

        [TestMethod]
        public void Scan_UnreadableSubfolder_IsSkippedAndSiblingsStillScanned()
        {
            var fs = new FakeFileSystem()
                .AddFile(@"C:\Pics\Locked\secret.jpg")
                .AddFile(@"C:\Pics\Open\a.jpg")
                .AddFile(@"C:\Pics\Zebra\b.jpg")
                .MakeUnreadable(@"C:\Pics\Locked");
            var repository = new PictureRepository(fs);

            repository.Scan(@"C:\Pics");

            Assert.AreEqual(2, repository.Count);
            StringAssert.Contains(File.ReadAllText(Log.FilePath), @"C:\Pics\Locked");
        }

        [TestMethod]
        public void Scan_MissingRootFolder_LogsAndDoesNotThrow()
        {
            var repository = new PictureRepository(new FakeFileSystem());

            repository.Scan(@"D:\MovedAway");

            Assert.AreEqual(0, repository.Count);
            StringAssert.Contains(File.ReadAllText(Log.FilePath), @"D:\MovedAway");
        }

        [TestMethod]
        public void Scan_SkipsReparsePoints()
        {
            var fs = new FakeFileSystem()
                .AddFile(@"C:\Pics\a.jpg")
                .AddFile(@"C:\Pics\Loop\b.jpg")
                .MakeReparsePoint(@"C:\Pics\Loop");
            var repository = new PictureRepository(fs);

            repository.Scan(@"C:\Pics");

            Assert.AreEqual(1, repository.Count);
        }

        [TestMethod]
        public void AddKnownFile_MissingFile_ReturnsNull()
        {
            var repository = new PictureRepository(new FakeFileSystem());

            Assert.IsNull(repository.AddKnownFile(@"C:\Old\gone.jpg"));
            Assert.AreEqual(0, repository.Count);
        }

        [TestMethod]
        public void AddKnownFile_ThenScanWithDifferentCase_DoesNotDuplicate()
        {
            var fs = new FakeFileSystem().AddFile(@"C:\Pics\a.jpg");
            var repository = new PictureRepository(fs);

            Picture hinted = repository.AddKnownFile(@"c:\pics\A.JPG");
            repository.Scan(@"C:\Pics");

            Assert.IsNotNull(hinted);
            Assert.AreEqual(1, repository.Count);
        }

        [TestMethod]
        public void GetRandomPicture_Empty_ReturnsNull()
        {
            Assert.IsNull(new PictureRepository(new FakeFileSystem()).GetRandomPicture());
        }

        [TestMethod]
        public void Scan_PicturesInSameFolder_ShareOneFolder()
        {
            var fs = new FakeFileSystem().AddFile(@"C:\Pics\a.jpg").AddFile(@"C:\Pics\b.jpg");
            var repository = new PictureRepository(fs);

            repository.Scan(@"C:\Pics");
            Picture a = repository.AddKnownFile(@"C:\Pics\a.jpg");

            Assert.AreEqual(2, a.Parent.Count);
        }
    }
}
