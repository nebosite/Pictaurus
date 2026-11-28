using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class PictureDetailsTextTests
    {
        static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

        [DataTestMethod]
        [DataRow(0L, "0 bytes")]
        [DataRow(1023L, "1,023 bytes")]
        [DataRow(1536L, "1.5 KB")]
        [DataRow(3565158L, "3.4 MB")]
        [DataRow(5368709120L, "5 GB")]
        public void FileSize_UsesBinaryUnits(long bytes, string expected)
        {
            Assert.AreEqual(expected, PictureDetailsText.FileSize(bytes, English));
        }

        [TestMethod]
        public void Resolution_ShowsPixelsAndMegapixels()
        {
            Assert.AreEqual("4,032 × 3,024  (12.2 MP)", PictureDetailsText.Resolution(new Size(4032, 3024), English));
        }

        [TestMethod]
        public void Location_FormatsHemispheres()
        {
            Assert.AreEqual("47.60621° N, 122.33207° W",
                PictureDetailsText.Location(new GpsPosition(47.606211, -122.332069), English));
            Assert.AreEqual("33.85° S, 151.2° E",
                PictureDetailsText.Location(new GpsPosition(-33.85, 151.2), English));
        }

        [TestMethod]
        public void Location_Unknown()
        {
            Assert.AreEqual("Unknown", PictureDetailsText.Location(null, English));
        }

        [TestMethod]
        public void Lines_TakenDateFromCamera()
        {
            var details = new PictureDetails(new DateTime(2019, 7, 4, 18, 30, 0), true, null, 2048, new Size(10, 10), null, false);

            var lines = PictureDetailsText.Lines(details, English);

            Assert.AreEqual("Taken", lines[0].Key);
            Assert.AreEqual("Thursday, July 4, 2019 6:30 PM", lines[0].Value);
        }

        [TestMethod]
        public void Lines_FileDateWhenNoCameraDate()
        {
            var details = new PictureDetails(new DateTime(2019, 7, 4, 18, 30, 0), false, null, 2048, new Size(10, 10), null, false);

            Assert.AreEqual("File date", PictureDetailsText.Lines(details, English)[0].Key);
        }

        [TestMethod]
        public void Lines_InOrder_WithoutDescription()
        {
            var details = new PictureDetails(DateTime.Now, true, new GpsPosition(1, 2), 2048, new Size(10, 10), null, false);

            CollectionAssert.AreEqual(new[] { "Taken", "Location", "Size", "Resolution" },
                PictureDetailsText.Lines(details, English).Select(l => l.Key).ToArray());
        }
    }
}
