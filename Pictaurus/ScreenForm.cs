using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>One borderless window per monitor (or the little control-panel preview).</summary>
    internal partial class ScreenForm : Form, IMessageFilter
    {
        const int GWL_STYLE = -16;
        const int WS_CHILD = 0x40000000;
        const int WS_POPUP = unchecked((int)0x80000000);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        readonly ConsolidatedViewer _masterViewer;
        readonly Rectangle _targetBounds;
        readonly bool _isPreview;

        public Panel DisplayPanel { get { return displayPanel; } }

        /// <summary>A full-screen window covering the given monitor bounds (in physical pixels).</summary>
        internal ScreenForm(Rectangle bounds, ConsolidatedViewer masterViewer, bool topMost)
        {
            _masterViewer = masterViewer;
            _targetBounds = bounds;
            InitializeComponent();
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            TopMost = topMost;
            Bounds = bounds;
            Application.AddMessageFilter(this);
            FormClosed += (s, e) => Application.RemoveMessageFilter(this);
        }

        /// <summary>A child window filling the control panel's preview box.</summary>
        internal ScreenForm(IntPtr previewWindow, ConsolidatedViewer masterViewer)
        {
            _masterViewer = masterViewer;
            _isPreview = true;
            InitializeComponent();
            buttonClose.Visible = false;
            ShowInTaskbar = false;

            // As a child of the preview box, this window is destroyed when the dialog closes.
            SetParent(Handle, previewWindow);
            SetWindowLong(Handle, GWL_STYLE, (GetWindowLong(Handle, GWL_STYLE) | WS_CHILD) & ~WS_POPUP);

            RECT parent;
            GetClientRect(previewWindow, out parent);
            Location = Point.Empty;
            Size = new Size(parent.Right - parent.Left, parent.Bottom - parent.Top);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!_isPreview) Bounds = _targetBounds;
        }

        /// <summary>
        /// Moving onto a monitor with a different scale makes Windows resize the window.
        /// The window must cover the monitor exactly, so put the bounds back.
        /// </summary>
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            if (!_isPreview) Bounds = _targetBounds;
        }

        /// <summary>A click, or a tap on a touch screen, enters interaction mode (paused, buttons showing).</summary>
        private void ScreenForm_MouseClick(object sender, MouseEventArgs e)
        {
            if (!_isPreview) _masterViewer.OnUserInteraction();
        }

        private void displayPanel_Paint(object sender, PaintEventArgs e)
        {
            _masterViewer.DrawMe(sender);
        }

        private void displayPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (!_isPreview) _masterViewer.OnUserInteraction();
        }

        private void ScreenForm_KeyDown(object sender, KeyEventArgs e)
        {
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            _masterViewer.SaveState();
            Application.Exit();
        }

        private void ScreenForm_Load(object sender, EventArgs e)
        {
            _masterViewer.AddForm(this);
            _masterViewer.BackgroundColor = BackColor;
        }

        const int WM_KEYDOWN = 0x0100;
        const int WM_KEYUP = 0x0101;
        const long KeyRepeatFlag = 1L << 30; // lParam bit 30: the key was already down

        public bool PreFilterMessage(ref Message msg)
        {
            if (msg.Msg == WM_KEYUP) return true;
            if (msg.Msg != WM_KEYDOWN) return false;

            // WParam is pointer-sized; a direct (int) cast can overflow on 64-bit.
            var key = (Keys)(int)(msg.WParam.ToInt64() & 0xFFFF);
            bool isRepeat = (msg.LParam.ToInt64() & KeyRepeatFlag) != 0;
            _masterViewer.HandleKeyCommand(key, Control.ModifierKeys, isRepeat);
            return true;
        }

        private void buttonResume_Click(object sender, EventArgs e)
        {
            _masterViewer.Resume();
        }

        internal void Resume()
        {
            buttonResume.Visible = false; 
        }

        internal void Pause()
        {
            if(!buttonResume.Visible)
            {
                buttonResume.Visible = true;
                this.Invalidate();
            }
        }

        internal Bitmap GetCurrentBitmap()
        {
            return _currentBitmap;
        }

        /// <summary>The picture this screen is showing (set once it has finished loading).</summary>
        internal Picture CurrentPicture { get; private set; }

        Bitmap _currentBitmap;
        Picture _requestedPicture;
        int _loadVersion;

        /// <summary>
        /// Starts loading the picture on a worker thread, already scaled to this screen, and shows
        /// it when ready. A slow file (network, OneDrive) never blocks the UI. If another picture
        /// is requested meanwhile, the older result is thrown away.
        /// </summary>
        internal void ShowPicture(Picture picture)
        {
            _requestedPicture = picture;
            int version = ++_loadVersion;
            Size area = displayPanel.ClientSize;
            string path = picture.Name;
            if (area.Width <= 0 || area.Height <= 0) return; // nowhere to draw yet; Resize reloads it

            Task.Run(() => LoadOrDescribeError(path, area)).ContinueWith(task =>
            {
                Bitmap bitmap = task.Result;
                if (IsDisposed || !IsHandleCreated)
                {
                    bitmap?.Dispose();
                    return;
                }
                try
                {
                    BeginInvoke((Action)(() => ApplyLoadedBitmap(version, picture, bitmap)));
                }
                catch (InvalidOperationException)
                {
                    bitmap?.Dispose(); // the form closed while the picture was loading
                }
            }, TaskScheduler.Default);
        }

        static Bitmap LoadOrDescribeError(string path, Size area)
        {
            try
            {
                return ImageLoader.Load(path, area);
            }
            catch (ImageLoadException e)
            {
                Log.Error("Can't show picture", e);
                return ImageLoader.CreateErrorImage(e.Message, area);
            }
            catch (Exception e)
            {
                // Thread boundary: anything unexpected is logged here rather than lost in the task.
                Log.Error("Unexpected error loading " + path, e);
                return null;
            }
        }

        void ApplyLoadedBitmap(int version, Picture picture, Bitmap bitmap)
        {
            if (version != _loadVersion || IsDisposed)
            {
                bitmap?.Dispose();
                return;
            }
            if (bitmap == null) return;

            _currentBitmap?.Dispose();
            _currentBitmap = bitmap;
            CurrentPicture = picture;
            _masterViewer.DrawMe(displayPanel);
        }

        /// <summary>Reload at the new size so the cached bitmap always matches the screen.</summary>
        private void displayPanel_Resize(object sender, EventArgs e)
        {
            if (_requestedPicture != null && displayPanel.ClientSize.Width > 0 && displayPanel.ClientSize.Height > 0)
            {
                ShowPicture(_requestedPicture);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _currentBitmap?.Dispose();
            _currentBitmap = null;
        }

        private void displayPanel_Layout(object sender, LayoutEventArgs e)
        {

        }

        private void displayPanel_MouseMove(object sender, MouseEventArgs e)
        {

        }
    }
}
