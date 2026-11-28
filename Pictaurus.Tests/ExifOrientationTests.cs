using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ExifOrientationTests
    {
        [DataTestMethod]
        [DataRow(1, RotateFlipType.RotateNoneFlipNone)]
        [DataRow(2, RotateFlipType.RotateNoneFlipX)]
        [DataRow(3, RotateFlipType.Rotate180FlipNone)]
        [DataRow(4, RotateFlipType.Rotate180FlipX)]
        [DataRow(5, RotateFlipType.Rotate90FlipX)]
        [DataRow(6, RotateFlipType.Rotate90FlipNone)]
        [DataRow(7, RotateFlipType.Rotate270FlipX)]
        [DataRow(8, RotateFlipType.Rotate270FlipNone)]
        [DataRow(0, RotateFlipType.RotateNoneFlipNone)]
        [DataRow(9, RotateFlipType.RotateNoneFlipNone)]
        public void ToRotateFlip_MapsEachOrientation(int orientation, RotateFlipType expected)
        {
            Assert.AreEqual(expected, ExifOrientation.ToRotateFlip(orientation));
        }

        [DataTestMethod]
        [DataRow(1, false)]
        [DataRow(3, false)]
        [DataRow(5, true)]
        [DataRow(6, true)]
        [DataRow(7, true)]
        [DataRow(8, true)]
        public void SwapsDimensions_TrueOnlyForSidewaysOrientations(int orientation, bool expected)
        {
            Assert.AreEqual(expected, ExifOrientation.SwapsDimensions(ExifOrientation.ToRotateFlip(orientation)));
        }

        [TestMethod]
        public void Read_ImageWithoutTag_ReturnsUpright()
        {
            using (var bitmap = new Bitmap(4, 4))
            {
                Assert.AreEqual(1, ExifOrientation.Read(bitmap));
            }
        }
    }
}
