using System;
using System.Drawing;

namespace Pictaurus
{
    /// <summary>
    /// Square cells, as large as possible, so that every item fits on one screen without
    /// scrolling. The grid is centred, and filled row by row.
    /// </summary>
    internal class ThumbnailGridLayout
    {
        readonly int _count;
        readonly Point _origin;

        public ThumbnailGridLayout(int count, Size area)
        {
            _count = count;
            if (count <= 0 || area.Width <= 0 || area.Height <= 0) return;

            for (int columns = 1; columns <= count; columns++)
            {
                int rows = (count + columns - 1) / columns;
                int cell = Math.Min(area.Width / columns, area.Height / rows);
                if (cell > CellSize)
                {
                    CellSize = cell;
                    Columns = columns;
                    Rows = rows;
                }
            }

            int rowsUsed = (count + Columns - 1) / Columns;
            _origin = new Point((area.Width - Columns * CellSize) / 2, (area.Height - rowsUsed * CellSize) / 2);
        }

        public int Columns { get; private set; }
        public int Rows { get; private set; }
        public int CellSize { get; private set; }

        public Rectangle CellBounds(int index)
        {
            return new Rectangle(
                _origin.X + (index % Columns) * CellSize,
                _origin.Y + (index / Columns) * CellSize,
                CellSize,
                CellSize);
        }

        /// <summary>The item under the point, or -1 for empty space.</summary>
        public int IndexAt(Point point)
        {
            if (CellSize == 0) return -1;
            int x = point.X - _origin.X;
            int y = point.Y - _origin.Y;
            if (x < 0 || y < 0) return -1;

            int column = x / CellSize;
            int row = y / CellSize;
            if (column >= Columns) return -1;
            int index = row * Columns + column;
            return index < _count ? index : -1;
        }
    }
}
