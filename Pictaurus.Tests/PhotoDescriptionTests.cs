using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    /// <summary>
    /// Writes real files. These tests guard the owner's photos: a description edit must not
    /// change a single pixel.
    /// </summary>
    [TestClass]
    public class PhotoDescriptionTests
    {
        TestImages _images;

        [TestInitialize]
        public void Setup()
        {
            _images = new TestImages();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _images.Dispose();
        }

        [TestMethod]
        public void Write_ThenRead_RoundTrips()
        {
            string path = _images.Jpeg("a.jpg", 64, 48);

            PhotoDescription.Write(path, "Grandma's 80th birthday");

            Assert.AreEqual("Grandma's 80th birthday", PhotoDescription.Read(path));
        }

        [TestMethod]
        public void Write_NonAsciiText_RoundTrips()
        {
            string path = _images.Jpeg("b.jpg", 64, 48);

            PhotoDescription.Write(path, "Café in København — 日本");

            Assert.AreEqual("Café in København — 日本", PhotoDescription.Read(path));
        }

        [TestMethod]
        public void Write_IsStoredInExifImageDescription_SoOtherAppsSeeIt()
        {
            string path = _images.Jpeg("c.jpg", 64, 48);

            PhotoDescription.Write(path, "Beach day");

            using (var stream = new MemoryStream(File.ReadAllBytes(path)))
            using (Image image = Image.FromStream(stream))
            {
                string stored = Encoding.UTF8.GetString(image.GetPropertyItem(0x010E).Value).TrimEnd('\0');
                Assert.AreEqual("Beach day", stored);
            }
        }

        [TestMethod]
        public void Write_DoesNotChangeAnyPixel()
        {
            string path = _images.Jpeg("d.jpg", 64, 48);
            using (Bitmap before = Decode(path))
            {
                PhotoDescription.Write(path, "Lossless please");

                using (Bitmap after = Decode(path))
                {
                    Assert.AreEqual(before.Size, after.Size);
                    for (int y = 0; y < before.Height; y++)
                        for (int x = 0; x < before.Width; x++)
                            Assert.AreEqual(before.GetPixel(x, y), after.GetPixel(x, y), $"pixel {x},{y} changed");
                }
            }
        }

        [TestMethod]
        public void Write_Empty_ClearsTheDescription()
        {
            string path = _images.Jpeg("e.jpg", 64, 48);
            PhotoDescription.Write(path, "something");

            PhotoDescription.Write(path, "");

            Assert.AreEqual("", PhotoDescription.Read(path));
        }

        [TestMethod]
        public void Read_NoDescription_IsEmpty()
        {
            Assert.AreEqual("", PhotoDescription.Read(_images.Jpeg("f.jpg", 64, 48)));
        }

        [DataTestMethod]
        [DataRow("a.jpg", true)]
        [DataRow("a.JPEG", true)]
        [DataRow("a.tif", true)]
        [DataRow("a.png", false)]
        [DataRow("a.bmp", false)]
        [DataRow("a.gif", false)]
        public void IsSupported_OnlyFormatsThatCanStoreADescription(string name, bool expected)
        {
            Assert.AreEqual(expected, PhotoDescription.IsSupported(name));
        }

        static Bitmap Decode(string path)
        {
            using (var stream = new MemoryStream(File.ReadAllBytes(path)))
            using (Image image = Image.FromStream(stream))
            {
                return new Bitmap(image);
            }
        }
    }
}
