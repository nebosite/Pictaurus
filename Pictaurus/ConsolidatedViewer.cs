using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>
    /// Coordinates all of the display windows: it advances pictures round-robin across the
    /// screens, handles keyboard commands, and draws.
    /// </summary>
    internal class ConsolidatedViewer
    {
        readonly Timer _timer = new Timer();
        readonly List<ScreenForm> _forms = new List<ScreenForm>();
        readonly Dictionary<Panel, ScreenForm> _formLookup = new Dictionary<Panel, ScreenForm>();
        readonly PictureViewModel _viewModel;
        readonly PlaybackController _playback;
        readonly ISettingsStore _settings;
        int _nextForm;
        int _lastDrawnForm = -1;
        int _initFrames;
        Font _captionFont;

        public ConsolidatedViewer(PictureViewModel viewModel, PlaybackController playback, ISettingsStore settings)
        {
            _viewModel = viewModel;
            _playback = playback;
            _settings = settings;
            BackgroundColor = Color.Black;
            _timer.Tick += TimerTick;
            _timer.Interval = 500; // only compares times; slower ticks save battery
            _timer.Enabled = true;
        }

        public Color BackgroundColor { get; set; }

        void TimerTick(object sender, EventArgs e)
        {
            if (_initFrames > 0)
            {
                _initFrames--;
                _playback.AdvanceImmediately();
            }

            if (_playback.CheckAutoResume()) SetFormsPaused(false);
            if (_playback.IsAdvanceDue) Navigate(() => _viewModel.GoForward(1), false);
        }

        /// <summary>Moves to a picture and shows it on the next screen in turn.</summary>
        void Navigate(Action move, bool byUser)
        {
            move();
            Picture picture = _viewModel.CurrentPicture;
            if (picture == null || _forms.Count == 0) return; // nothing found yet: try again next tick

            ScreenForm form = _forms[_nextForm];
            form.ShowPicture(picture); // loads in the background and draws when ready
            _lastDrawnForm = _nextForm;
            _nextForm = (_nextForm + 1) % _forms.Count;

            if (byUser)
            {
                _playback.OnUserNavigated();
                SetFormsPaused(true);
            }
            _playback.OnAdvanced();
        }

        internal void DrawMe(object sender)
        {
            var displayPanel = (Panel)sender;
            ScreenForm parentForm = _formLookup[displayPanel];
            Bitmap bitmap = parentForm.GetCurrentBitmap();
            if (bitmap == null) return;

            Rectangle target = ImageFit.Fit(bitmap.Size, displayPanel.ClientSize);
            if (target.IsEmpty) return;

            try
            {
                // The bitmap was loaded at this panel's size, so normally this is a straight copy.
                // If the panel has just been resized, GDI+ stretches it until the reload arrives.
                using (Graphics g = Graphics.FromHwnd(displayPanel.Handle))
                {
                    g.Clear(BackgroundColor);
                    if (target.Size == bitmap.Size) g.DrawImageUnscaled(bitmap, target.Location);
                    else g.DrawImage(bitmap, target);

                    if (_playback.IsPaused && parentForm.CurrentPicture != null)
                    {
                        string caption = PictureCaption.FromPath(parentForm.CurrentPicture.Name);
                        g.DrawString(caption, _captionFont, Brushes.Black, 1, 1);
                        g.DrawString(caption, _captionFont, Brushes.White, 0, 0);
                    }
                }
            }
            catch (Exception e) when (e is ExternalException || e is ArgumentException || e is OutOfMemoryException)
            {
                Log.Error("Drawing failed for " + parentForm.CurrentPicture?.Name, e);
            }
        }

        internal void HandleKeyCommand(Keys key, Keys modifiers, bool isRepeat)
        {
            int stepSize = 1;
            if ((modifiers & Keys.Shift) != 0) stepSize = 10;
            if ((modifiers & Keys.Control) != 0) stepSize = 100000;

            switch (key)
            {
                case Keys.Left: Navigate(() => _viewModel.GoBack(stepSize), true); break;
                case Keys.Right: Navigate(() => _viewModel.GoForward(stepSize), true); break;
                case Keys.Up: Navigate(() => _viewModel.GoUp(stepSize), true); break;
                case Keys.Down: Navigate(() => _viewModel.GoDown(stepSize), true); break;
                case Keys.P:
                case Keys.Space:
                    if (isRepeat) break; // holding the key down must not toggle back and forth
                    _playback.TogglePause(hard: key == Keys.P);
                    SetFormsPaused(_playback.IsPaused);
                    break;
                case Keys.C:
                    CopyCurrentPicture();
                    break;
                case Keys.Escape:
                    SaveState();
                    Application.Exit();
                    break;
            }
        }

        /// <summary>A click or tap on a screen: pause, showing the Resume and Close buttons.</summary>
        internal void OnUserInteraction()
        {
            _playback.OnUserInteraction();
            SetFormsPaused(true);
        }

        /// <summary>The Resume button was pressed.</summary>
        internal void Resume()
        {
            _playback.ResumeManually();
            SetFormsPaused(false);
        }

        void CopyCurrentPicture()
        {
            if (_lastDrawnForm < 0) return;
            Picture picture = _forms[_lastDrawnForm].CurrentPicture;
            if (picture == null) return;

            try
            {
                using (Bitmap fullSize = ImageLoader.LoadFullSize(picture.Name))
                {
                    Clipboard.SetImage(fullSize);
                }
            }
            catch (ImageLoadException e)
            {
                Log.Error("Couldn't copy the picture", e);
            }
            catch (ExternalException e)
            {
                Log.Error("Couldn't copy the picture: the clipboard is in use", e);
            }
        }

        void SetFormsPaused(bool paused)
        {
            foreach (ScreenForm form in _forms)
            {
                if (paused) form.Pause();
                else form.Resume();
            }
        }

        internal void AddForm(ScreenForm screenForm)
        {
            if (_captionFont == null) _captionFont = new Font("Arial", 14f);
            _forms.Add(screenForm);
            _formLookup.Add(screenForm.DisplayPanel, screenForm);
        }

        internal void SaveState()
        {
            _settings.SaveRecentPictures(_viewModel.RecentNames());
        }

        /// <summary>Called once the forms exist: re-shows the most recent pictures, one per screen.</summary>
        internal void Init()
        {
            _initFrames = _forms.Count;
            _viewModel.GoBack(_initFrames);
        }
    }
}
