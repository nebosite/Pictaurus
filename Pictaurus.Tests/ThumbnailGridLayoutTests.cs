using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class ThumbnailGridLayoutTests
    {
        [TestMethod]
        public void FullHistoryOn4K_FitsEveryCellOnScreen()
        {
            int count = ThumbnailStore.DefaultCapacity;
            var layout = new ThumbnailGridLayout(count, new Size(3840, 2160));

            Assert.IsTrue(layout.Columns * layout.Rows >= count);
            Assert.IsTrue(layout.Columns * layout.CellSize <= 3840);
            Assert.IsTrue(layout.Rows * layout.CellSize <= 2160);
            Assert.IsTrue(layout.CellSize >= 190, "cells should be as large as possible; got " + layout.CellSize);
        }

        [TestMethod]
        public void FullHistoryOn1080p_StillFits()
        {
            int count = ThumbnailStore.DefaultCapacity;
            var layout = new ThumbnailGridLayout(count, new Size(1920, 1080));

            Rectangle last = layout.CellBounds(count - 1);
            Assert.IsTrue(new Rectangle(0, 0, 1920, 1080).Contains(last));
            Assert.IsTrue(layout.CellSize >= 95);
        }

        [TestMethod]
        public void CellBounds_FillRowsLeftToRight()
        {
            var layout = new ThumbnailGridLayout(4, new Size(200, 200));

            Assert.AreEqual(2, layout.Columns);
            Assert.AreEqual(new Rectangle(0, 0, 100, 100), layout.CellBounds(0));
            Assert.AreEqual(new Rectangle(100, 0, 100, 100), layout.CellBounds(1));
            Assert.AreEqual(new Rectangle(0, 100, 100, 100), layout.CellBounds(2));
        }

        [TestMethod]
        public void Grid_IsCentredInTheArea()
        {
            var layout = new ThumbnailGridLayout(1, new Size(300, 100));

            Assert.AreEqual(new Rectangle(100, 0, 100, 100), layout.CellBounds(0));
        }

        [TestMethod]
        public void IndexAt_FindsTheCellUnderThePoint()
        {
            var layout = new ThumbnailGridLayout(4, new Size(200, 200));

            Assert.AreEqual(0, layout.IndexAt(new Point(10, 10)));
            Assert.AreEqual(3, layout.IndexAt(new Point(150, 150)));
        }

        [TestMethod]
        public void IndexAt_EmptyCellOrOutside_IsMinusOne()
        {
            var layout = new ThumbnailGridLayout(3, new Size(200, 200));

            Assert.AreEqual(-1, layout.IndexAt(new Point(150, 150)), "4th cell is empty");
            Assert.AreEqual(-1, layout.IndexAt(new Point(500, 10)));
            Assert.AreEqual(-1, layout.IndexAt(new Point(-1, 10)));
        }

        [TestMethod]
        public void NoItems_HasNoCells()
        {
            var layout = new ThumbnailGridLayout(0, new Size(200, 200));

            Assert.AreEqual(0, layout.Columns);
            Assert.AreEqual(-1, layout.IndexAt(new Point(10, 10)));
        }
    }
}
