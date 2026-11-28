using System;
using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ExifReaderTests
    {
        [TestMethod]
        public void DateTaken_PrefersDateTimeOriginal()
        {
            using (var image = new Bitmap(4, 4))
            {
                ExifProperties.SetAscii(image, 0x0132, "2020:01:01 00:00:00");
                ExifProperties.SetAscii(image, 0x9003, "2019:07:04 18:30:05");

                Assert.AreEqual(new DateTime(2019, 7, 4, 18, 30, 5), ExifReader.DateTaken(image));
            }
        }

        [TestMethod]
        public void DateTaken_FallsBackToDateTime()
        {
            using (var image = new Bitmap(4, 4))
            {
                ExifProperties.SetAscii(image, 0x0132, "2020:02:03 04:05:06");

                Assert.AreEqual(new DateTime(2020, 2, 3, 4, 5, 6), ExifReader.DateTaken(image));
            }
        }

        [DataTestMethod]
        [DataRow("0000:00:00 00:00:00")]
        [DataRow("garbage")]
        [DataRow("")]
        public void DateTaken_UnusableValue_IsNull(string text)
        {
            using (var image = new Bitmap(4, 4))
            {
                ExifProperties.SetAscii(image, 0x9003, text);

                Assert.IsNull(ExifReader.DateTaken(image));
            }
        }

        [TestMethod]
        public void DateTaken_NoTags_IsNull()
        {
            using (var image = new Bitmap(4, 4)) Assert.IsNull(ExifReader.DateTaken(image));
        }

        [TestMethod]
        public void Location_ConvertsDegreesMinutesSecondsAndHemispheres()
        {
            using (var image = new Bitmap(4, 4))
            {
                // Seattle: 47° 36' 22.36" N, 122° 19' 55.45" W
                ExifProperties.SetGps(image, 47, 36, 22.36, 'N', 122, 19, 55.45, 'W');

                GpsPosition position = ExifReader.Location(image);

                Assert.AreEqual(47.606211, position.Latitude, 0.00001);
                Assert.AreEqual(-122.332069, position.Longitude, 0.00001);
            }
        }

        [TestMethod]
        public void Location_SouthernAndEasternHemispheres()
        {
            using (var image = new Bitmap(4, 4))
            {
                ExifProperties.SetGps(image, 33, 51, 0, 'S', 151, 12, 0, 'E');

                GpsPosition position = ExifReader.Location(image);

                Assert.IsTrue(position.Latitude < 0);
                Assert.IsTrue(position.Longitude > 0);
            }
        }

        [TestMethod]
        public void Location_Missing_IsNull()
        {
            using (var image = new Bitmap(4, 4)) Assert.IsNull(ExifReader.Location(image));
        }
    }
}
