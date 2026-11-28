using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class PictureFolderTests
    {
        PictureFolder _folder;
        Picture _a, _b, _c;

        [TestInitialize]
        public void Setup()
        {
            _folder = new PictureFolder(@"C:\Pics");
            _c = new Picture(@"C:\Pics\c.jpg");
            _a = new Picture(@"C:\Pics\A.jpg");
            _b = new Picture(@"C:\Pics\b.jpg");
            // Added out of order, as background scan threads may.
            _folder.AddPicture(_c);
            _folder.AddPicture(_a);
            _folder.AddPicture(_b);
        }

        [TestMethod]
        public void GetNext_FollowsNameOrder_RegardlessOfInsertionOrder()
        {
            Assert.AreSame(_b, _folder.GetNext(_a, 1));
            Assert.AreSame(_c, _folder.GetNext(_b, 1));
        }

        [TestMethod]
        public void GetNext_ClampsAtLastPicture()
        {
            Assert.AreSame(_c, _folder.GetNext(_a, 100000));
        }

        [TestMethod]
        public void GetPrev_ClampsAtFirstPicture()
        {
            Assert.AreSame(_a, _folder.GetPrev(_c, 100000));
        }

        [TestMethod]
        public void AddPicture_SetsParentAndIgnoresDuplicates()
        {
            _folder.AddPicture(_a);

            Assert.AreSame(_folder, _a.Parent);
            Assert.AreEqual(3, _folder.Count);
        }

        [TestMethod]
        public void GetNext_PictureNotInFolder_ReturnsSamePicture()
        {
            var stranger = new Picture(@"C:\Elsewhere\x.jpg");

            Assert.AreSame(stranger, _folder.GetNext(stranger, 1));
        }
    }
}
