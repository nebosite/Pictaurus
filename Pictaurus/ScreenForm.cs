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
            CreateHelpButtonAndVersionBadge();
            _descriptionEditor = new DescriptionEditor(displayPanel, _info.InfoFont);
            _descriptionEditor.Started += () => _masterViewer.OnEditingStarted();
            _descriptionEditor.Typing += () => _masterViewer.NoteInteraction();
            _descriptionEditor.Ended += () =>
            {
                _masterViewer.OnEditingEnded();
                displayPanel.Invalidate();
            };
            Bounds = bounds;
            Application.AddMessageFilter(this);
            FormClosed += (s, e) => Application.RemoveMessageFilter(this);
        }

        Button _buttonHelp;
        Label _versionBadge;

        /// <summary>The ? button sits left of X; the version badge sits in the lower-right corner.</summary>
        void CreateHelpButtonAndVersionBadge()
        {
            _buttonHelp = new Button
            {
                Text = "?",
                Font = buttonClose.Font,
                Size = buttonClose.Size,
                Margin = Padding.Empty,
                Location = new Point(buttonClose.Left - buttonClose.Width - 4, buttonClose.Top),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                UseVisualStyleBackColor = true,
                TabStop = false,
            };
            _buttonHelp.Click += (s, e) => _masterViewer.ShowHelp(this);
            Controls.Add(_buttonHelp);
            _buttonHelp.BringToFront();

            _versionBadge = new Label
            {
                Text = ReleaseNotes.Current.Label,
                AutoSize = true,
                Font = new Font("Arial", 10F),
                ForeColor = Color.Gainsboro,
                BackColor = Color.Black,
                Cursor = Cursors.Hand,
                Padding = new Padding(6, 3, 6, 3),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Visible = false,
            };
            Controls.Add(_versionBadge);
            _versionBadge.Location = new Point(ClientSize.Width - _versionBadge.PreferredWidth - 4,
                ClientSize.Height - _versionBadge.PreferredHeight - 4);
            _versionBadge.Click += (s, e) => _masterViewer.ShowReleaseNotes(this);
            _versionBadge.BringToFront();
        }

        /// <summary>The X and ? buttons.</summary>
        internal void SetChromeVisible(bool visible)
        {
            if (_buttonHelp == null || _chromeVisible == visible) return;
            _chromeVisible = visible;
            buttonClose.Visible = visible;
            _buttonHelp.Visible = visible;
            displayPanel.Invalidate(); // the file name and details come and go with the buttons
        }

        bool _chromeVisible = true;

        /// <summary>The file name and details show while paused, and only while the X button does.</summary>
        bool DetailsVisible => _showCaption && _chromeVisible;

        internal void SetVersionVisible(bool visible)
        {
            if (_versionBadge != null && _versionBadge.Visible != visible) _versionBadge.Visible = visible;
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

        private void displayPanel_MouseClick(object sender, MouseEventArgs e)
        {
            if (_isPreview) return;
            if (DetailsVisible && _details != null && _details.CanEditDescription && CurrentPicture != null
                && _info.DescriptionBounds.Contains(e.Location))
            {
                _descriptionEditor.Begin(CurrentPicture.Name, _details, _info.DescriptionBounds);
                return;
            }
            _masterViewer.OnUserInteraction();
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
        }

        const int WM_KEYDOWN = 0x0100;
        const int WM_KEYUP = 0x0101;
        const long KeyRepeatFlag = 1L << 30; // lParam bit 30: the key was already down

        public bool PreFilterMessage(ref Message msg)
        {
            if (msg.Msg != WM_KEYDOWN && msg.Msg != WM_KEYUP) return false;

            // Keys meant for a dialog (help, release notes, settings) must reach it untouched.
            Control target = Control.FromChildHandle(msg.HWnd);
            if (target is TextBoxBase) return false;
            if (!(target?.FindForm() is ScreenForm)) return false;

            if (msg.Msg == WM_KEYUP) return true;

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

        /// <summary>Back to automatic mode: hide the Resume button and the caption.</summary>
        internal void Resume()
        {
            _descriptionEditor?.Finish();
            buttonResume.Visible = false;
            _showCaption = false;
            displayPanel.Invalidate();
        }

        /// <summary>Interaction mode: show the Resume button and the caption.</summary>
        internal void Pause()
        {
            buttonResume.Visible = true;
            if (!_showCaption)
            {
                _showCaption = true;
                displayPanel.Invalidate();
            }
        }

        /// <summary>"Resume mm:ss" while a timed pause counts down; plain "Resume" for an open-ended hold.</summary>
        internal void SetCountdown(TimeSpan? remaining)
        {
            string text = remaining.HasValue ? "Resume " + CountdownText.Format(remaining.Value) : "Resume";
            if (buttonResume.Text != text) buttonResume.Text = text;
        }

        /// <summary>Covers this screen with a control (the thumbnail grid) until HideOverlay.</summary>
        internal void ShowOverlay(Control overlay)
        {
            HideOverlay();
            _overlay = overlay;
            overlay.Dock = DockStyle.Fill;
            Controls.Add(overlay);
            overlay.BringToFront();
        }

        internal void HideOverlay()
        {
            if (_overlay == null) return;
            Controls.Remove(_overlay);
            _overlay.Dispose();
            _overlay = null;
        }

        /// <summary>The picture this screen is showing (set once it has finished loading).</summary>
        internal Picture CurrentPicture { get; private set; }

        readonly PictureInfoOverlay _info = new PictureInfoOverlay();
        readonly DescriptionEditor _descriptionEditor;
        PictureDetails _details;
        Bitmap _currentBitmap;
        Picture _requestedPicture;
        int _loadVersion;
        bool _showCaption;
        Control _overlay;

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
                LoadedPicture loaded = task.Result;
                if (IsDisposed || !IsHandleCreated)
                {
                    loaded?.Dispose();
                    return;
                }
                try
                {
                    BeginInvoke((Action)(() => ApplyLoadedPicture(version, picture, loaded)));
                }
                catch (InvalidOperationException)
                {
                    loaded?.Dispose(); // the form closed while the picture was loading
                }
            }, TaskScheduler.Default);
        }

        static LoadedPicture LoadOrDescribeError(string path, Size area)
        {
            try
            {
                PictureDetails details;
                Bitmap screen = ImageLoader.Load(path, area, out details);
                return new LoadedPicture(screen, ThumbnailStore.CreateThumbnail(screen), details);
            }
            catch (ImageLoadException e)
            {
                Log.Error("Can't show picture", e);
                return new LoadedPicture(ImageLoader.CreateErrorImage(e.Message, area), null, null);
            }
            catch (Exception e)
            {
                // Thread boundary: anything unexpected is logged here rather than lost in the task.
                Log.Error("Unexpected error loading " + path, e);
                return null;
            }
        }

        void ApplyLoadedPicture(int version, Picture picture, LoadedPicture loaded)
        {
            if (loaded == null) return;
            if (version != _loadVersion || IsDisposed)
            {
                loaded.Dispose();
                return;
            }

            if (_descriptionEditor != null)
            {
                _descriptionEditor.Finish(); // save an edit in progress before the picture changes
                _descriptionEditor.StatusMessage = null;
            }
            _currentBitmap?.Dispose();
            _currentBitmap = loaded.Screen;
            CurrentPicture = picture;
            _details = loaded.Details;
            displayPanel.Invalidate(); // composed off-screen, then shown in one step

            if (loaded.Thumbnail == null) return;
            if (_isPreview) loaded.Thumbnail.Dispose();
            else _masterViewer.RecordSeen(picture.Name, loaded.Thumbnail);
        }

        /// <summary>Draws the whole frame (background, picture, caption) into the panel's back buffer.</summary>
        private void displayPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Bitmap bitmap = _currentBitmap;
            if (bitmap == null) return;

            Rectangle target = ImageFit.Fit(bitmap.Size, displayPanel.ClientSize);
            if (target.IsEmpty) return;

            try
            {
                // Normally the bitmap was loaded at exactly this size. Right after a resize it is
                // stretched until the reload arrives.
                if (target.Size == bitmap.Size) g.DrawImageUnscaled(bitmap, target.Location);
                else g.DrawImage(bitmap, target);

                if (DetailsVisible && CurrentPicture != null)
                {
                    _info.Draw(g, displayPanel.ClientSize, PictureCaption.FromPath(CurrentPicture.Name), _details,
                        _descriptionEditor?.StatusMessage, _descriptionEditor?.IsEditing ?? false);
                }
            }
            catch (Exception ex) when (ex is ExternalException || ex is ArgumentException || ex is OutOfMemoryException)
            {
                Log.Error("Drawing failed for " + CurrentPicture?.Name, ex);
            }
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
            HideOverlay();
            _currentBitmap?.Dispose();
            _currentBitmap = null;
            _info.Dispose();
            _versionBadge?.Font.Dispose();
        }

        private void displayPanel_Layout(object sender, LayoutEventArgs e)
        {

        }

        private void displayPanel_MouseMove(object sender, MouseEventArgs e)
        {

        }
    }
}
