using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class PictureCaptionTests
    {
        [TestMethod]
        public void FromPath_ReturnsFolderAndFileName()
        {
            Assert.AreEqual(@"Vacation\IMG_1.jpg", PictureCaption.FromPath(@"C:\Users\me\Pictures\Vacation\IMG_1.jpg"));
        }

        [TestMethod]
        public void FromPath_HandlesUncPaths()
        {
            Assert.AreEqual(@"Photos\a.jpg", PictureCaption.FromPath(@"\\nas\share\Photos\a.jpg"));
        }

        [TestMethod]
        public void FromPath_ShortOrEmptyPaths()
        {
            Assert.AreEqual("a.jpg", PictureCaption.FromPath("a.jpg"));
            Assert.AreEqual(string.Empty, PictureCaption.FromPath(null));
        }
    }
}
