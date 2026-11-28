using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Pictaurus
{

    internal partial class ScreenForm : Form, IMessageFilter
    {
        #region Preview API's

        [DllImport("user32.dll")]
        static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr hWnd, out Rectangle lpRect);


        #endregion

        bool IsPreviewMode = false;
        ConsolidatedViewer _masterViewer;

        public bool IsPaused => buttonResume.Visible;

        public Panel DisplayPanel { get { return displayPanel; } }

        internal ScreenForm(Rectangle bounds, ConsolidatedViewer masterViewer)
        {
            _masterViewer = masterViewer;
            SetupScreenSaver();
            InitializeComponent();
            this.Bounds = bounds;
            Application.AddMessageFilter(this);
            this.FormClosed += (s, e) => Application.RemoveMessageFilter(this); 
        }

        internal ScreenForm(IntPtr PreviewHandle, ConsolidatedViewer masterViewer)
        {
            _masterViewer = masterViewer;
            InitializeComponent();
            //set the preview window as the parent of this window  
            SetParent(this.Handle, PreviewHandle);

            //make this a child window, so when the select screensaver dialog closes, this will also close  
            SetWindowLong(this.Handle, -16, new IntPtr(GetWindowLong(this.Handle, -16) | 0x40000000));

            //set our window's size to the size of our window's new parent  
            Rectangle ParentRect;
            GetClientRect(PreviewHandle, out ParentRect);
            this.Size = ParentRect.Size;

            //set our location at (0, 0)  
            this.Location = new Point(0, 0);

            IsPreviewMode = true;
            buttonClose.Visible = false;
        }

        private void SetupScreenSaver()
        {
            // Use double buffering to improve drawing performance  
            //this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
            // Capture the mouse  
            this.Capture = true;

            // Set the application to full screen mode and hide the mouse  
            //Cursor.Hide();
            //Bounds = Screen.PrimaryScreen.Bounds;
            //WindowState = FormWindowState.Maximized;
            WindowState = FormWindowState.Normal;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            //BackgroundImageLayout = ImageLayout.Stretch;
        } 

        private void ScreenForm_MouseClick(object sender, MouseEventArgs e)
        {
            //Application.Exit();
        }

        private void displayPanel_Paint(object sender, PaintEventArgs e)
        {
            _masterViewer.DrawMe(sender);
        }

        private void displayPanel_MouseClick(object sender, MouseEventArgs e)
        {
            //Application.Exit();
        }

        private void ScreenForm_KeyDown(object sender, KeyEventArgs e)
        {
            //_masterViewer.KeyDown(sender, e);
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            _masterViewer.SaveState();
            Application.Exit();
        }

        private void ScreenForm_Load(object sender, EventArgs e)
        {
            if (_masterViewer == null)
            {
                MessageBox.Show("Unable to set up display correctly.");
                Application.Exit();
            }
            else
            {
                _masterViewer.AddForm(this);
                _masterViewer.BackgroundColor = this.BackColor;
            }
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
