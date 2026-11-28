using System;
using System.Drawing;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ImageLoaderTests
    {
        TestImages _images;
        string _originalLogPath;

        [TestInitialize]
        public void Setup()
        {
            _images = new TestImages();
            _originalLogPath = Log.FilePath;
            Log.FilePath = Path.Combine(_images.Directory, "log.txt");
        }

        [TestCleanup]
        public void Cleanup()
        {
            Log.FilePath = _originalLogPath;
            _images.Dispose();
        }

        [TestMethod]
        public void Load_ScalesToFitArea()
        {
            string path = _images.Jpeg("wide.jpg", 400, 200);

            using (Bitmap bitmap = ImageLoader.Load(path, new Size(100, 100)))
            {
                Assert.AreEqual(new Size(100, 50), bitmap.Size);
            }
        }

        [TestMethod]
        public void Load_DoesNotLockTheFile()
        {
            string path = _images.Jpeg("locked.jpg", 40, 20);

            using (ImageLoader.Load(path, new Size(40, 20)))
            {
                File.Delete(path); // throws IOException if the file were still open
            }

            Assert.IsFalse(File.Exists(path));
        }

        [TestMethod]
        public void Load_Orientation6_IsTurnedUpright()
        {
            string path = _images.Jpeg("sideways.jpg", 400, 200, orientation: 6);

            using (Bitmap bitmap = ImageLoader.Load(path, new Size(100, 100)))
            {
                Assert.AreEqual(new Size(50, 100), bitmap.Size, "rotated 90 degrees, so it is now portrait");
                // Rotate90 (clockwise) moves the red left half to the top.
                Color top = bitmap.GetPixel(25, 10);
                Assert.IsTrue(top.R > 200 && top.B < 80, "expected red at the top but got " + top);
            }
        }

        [TestMethod]
        public void LoadFullSize_KeepsResolutionAndAppliesOrientation()
        {
            string path = _images.Jpeg("full.jpg", 400, 200, orientation: 8);

            using (Bitmap bitmap = ImageLoader.LoadFullSize(path))
            {
                Assert.AreEqual(new Size(200, 400), bitmap.Size);
            }
        }

        [TestMethod]
        public void Load_CorruptFile_ThrowsImageLoadException()
        {
            string path = _images.Bytes("corrupt.jpg", new byte[] { 0xFF, 0xD8, 0x00, 0x01, 0x02, 0x03 });

            var e = Assert.ThrowsException<ImageLoadException>(() => ImageLoader.Load(path, new Size(100, 100)));
            Assert.AreEqual(path, e.Path);
        }

        [TestMethod]
        public void Load_EmptyFile_ThrowsImageLoadException()
        {
            string path = _images.Bytes("empty.jpg", new byte[0]);

            Assert.ThrowsException<ImageLoadException>(() => ImageLoader.Load(path, new Size(100, 100)));
        }

        [TestMethod]
        public void Load_MissingFile_ThrowsImageLoadException()
        {
            string path = Path.Combine(_images.Directory, "nope.jpg");

            Assert.ThrowsException<ImageLoadException>(() => ImageLoader.Load(path, new Size(100, 100)));
        }

        [TestMethod]
        public void Load_ReportsDetails_UprightResolutionSizeAndDescription()
        {
            string path = _images.Jpeg("details.jpg", 400, 200, orientation: 6);
            PhotoDescription.Write(path, "On the ferry");
            PictureDetails details;

            using (ImageLoader.Load(path, new Size(100, 100), out details))
            {
                Assert.AreEqual(new Size(200, 400), details.Resolution, "full size, turned upright");
                Assert.AreEqual(new FileInfo(path).Length, details.FileSize);
                Assert.AreEqual("On the ferry", details.Description);
                Assert.IsTrue(details.CanEditDescription);
                Assert.IsFalse(details.DateIsFromCamera, "test image has no camera date, so the file date is used");
            }
        }

        [TestMethod]
        public void Load_Png_CannotEditDescription()
        {
            string path = Path.Combine(_images.Directory, "p.png");
            using (var bitmap = new Bitmap(20, 10)) bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            PictureDetails details;

            using (ImageLoader.Load(path, new Size(20, 10), out details))
            {
                Assert.IsFalse(details.CanEditDescription);
                Assert.IsNull(details.Description);
            }
        }

        [TestMethod]
        public void CreateErrorImage_FillsTheArea()
        {
            using (Bitmap bitmap = ImageLoader.CreateErrorImage("boom", new Size(640, 480)))
            {
                Assert.AreEqual(new Size(640, 480), bitmap.Size);
            }
        }
    }
}
