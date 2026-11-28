using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>
    /// Shows every remembered thumbnail at once, newest first. Thumbnails load in the background
    /// and appear as they arrive. Clicking (or tapping) one raises PictureChosen.
    /// </summary>
    internal class ThumbnailGrid : Control
    {
        readonly ThumbnailStore _store;
        readonly IList<ThumbnailEntry> _entries;
        readonly Bitmap[] _thumbnails;
        readonly Font _messageFont = new Font("Arial", 16f);
        ThumbnailGridLayout _layout;
        int _hover = -1;
        volatile bool _closed;

        public ThumbnailGrid(ThumbnailStore store)
        {
            _store = store;
            _entries = store.Entries();
            _thumbnails = new Bitmap[_entries.Count];
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Black;
            _layout = new ThumbnailGridLayout(_entries.Count, Size.Empty);
        }

        /// <summary>The full path of the picture that was clicked.</summary>
        public event Action<string> PictureChosen;

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Task.Run(() => LoadThumbnails());
        }

        void LoadThumbnails()
        {
            for (int i = 0; i < _entries.Count && !_closed; i++)
            {
                Bitmap thumbnail;
                try
                {
                    thumbnail = _store.LoadThumbnail(_entries[i]);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException
                    || e is ArgumentException || e is OutOfMemoryException || e is ExternalException)
                {
                    Log.Error("Can't read thumbnail for " + _entries[i].PicturePath, e);
                    continue;
                }

                int index = i;
                try
                {
                    BeginInvoke((Action)(() => ShowThumbnail(index, thumbnail)));
                }
                catch (InvalidOperationException)
                {
                    thumbnail.Dispose(); // the grid was closed
                    return;
                }
            }
        }

        void ShowThumbnail(int index, Bitmap thumbnail)
        {
            if (_closed || IsDisposed)
            {
                thumbnail.Dispose();
                return;
            }
            _thumbnails[index] = thumbnail;
            Invalidate(_layout.CellBounds(index));
        }

        protected override void OnResize(EventArgs e)
        {
            _layout = new ThumbnailGridLayout(_entries.Count, ClientSize);
            base.OnResize(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            if (_entries.Count == 0)
            {
                TextRenderer.DrawText(g, "No pictures seen yet. Press Tab to go back.", _messageFont, ClientRectangle,
                    Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            for (int i = 0; i < _entries.Count; i++)
            {
                Rectangle cell = _layout.CellBounds(i);
                if (!cell.IntersectsWith(e.ClipRectangle)) continue;

                Rectangle inner = Rectangle.Inflate(cell, -3, -3);
                Bitmap thumbnail = _thumbnails[i];
                if (thumbnail == null)
                {
                    using (var placeholder = new SolidBrush(Color.FromArgb(30, 30, 30))) g.FillRectangle(placeholder, inner);
                }
                else
                {
                    Rectangle fit = ImageFit.Fit(thumbnail.Size, inner.Size);
                    fit.Offset(inner.Location);
                    g.DrawImage(thumbnail, fit);
                }

                if (i == _hover)
                {
                    using (var pen = new Pen(Color.Gold, 3)) g.DrawRectangle(pen, Rectangle.Inflate(cell, -2, -2));
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = _layout.IndexAt(e.Location);
            if (index == _hover) return;

            if (_hover >= 0) Invalidate(_layout.CellBounds(_hover));
            _hover = index;
            if (_hover >= 0) Invalidate(_layout.CellBounds(_hover));
            Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int index = _layout.IndexAt(e.Location);
            if (index >= 0) PictureChosen?.Invoke(_entries[index].PicturePath);
        }

        protected override void Dispose(bool disposing)
        {
            _closed = true;
            if (disposing)
            {
                foreach (Bitmap thumbnail in _thumbnails) thumbnail?.Dispose();
                _messageFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
