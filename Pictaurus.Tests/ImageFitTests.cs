using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ImageFitTests
    {
        [TestMethod]
        public void Fit_WideImageInTallArea_FillsWidthAndCentresVertically()
        {
            Rectangle result = ImageFit.Fit(new Size(400, 200), new Size(100, 100));

            Assert.AreEqual(new Rectangle(0, 25, 100, 50), result);
        }

        [TestMethod]
        public void Fit_TallImageInWideArea_FillsHeightAndCentresHorizontally()
        {
            Rectangle result = ImageFit.Fit(new Size(100, 200), new Size(1000, 100));

            Assert.AreEqual(new Rectangle(475, 0, 50, 100), result);
        }

        [TestMethod]
        public void Fit_SmallImage_IsScaledUp()
        {
            Rectangle result = ImageFit.Fit(new Size(10, 10), new Size(200, 100));

            Assert.AreEqual(new Rectangle(50, 0, 100, 100), result);
        }

        [TestMethod]
        public void Fit_ExtremePanorama_NeverProducesZeroHeight()
        {
            Rectangle result = ImageFit.Fit(new Size(20000, 5), new Size(1920, 1080));

            Assert.AreEqual(1920, result.Width);
            Assert.AreEqual(1, result.Height);
        }

        [DataTestMethod]
        [DataRow(0, 100, 100, 100)]
        [DataRow(100, 100, 0, 100)]
        [DataRow(100, 100, 100, 0)]
        public void Fit_ZeroSize_ReturnsEmpty(int imageW, int imageH, int areaW, int areaH)
        {
            Assert.IsTrue(ImageFit.Fit(new Size(imageW, imageH), new Size(areaW, areaH)).IsEmpty);
        }
    }
}
