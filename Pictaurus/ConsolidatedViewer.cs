using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>
    /// Coordinates all of the display windows: it advances pictures round-robin across the
    /// screens, handles keyboard commands, and owns the thumbnail grid.
    /// </summary>
    internal class ConsolidatedViewer
    {
        readonly Timer _timer = new Timer();
        readonly List<ScreenForm> _forms = new List<ScreenForm>();
        readonly PictureViewModel _viewModel;
        readonly PlaybackController _playback;
        readonly ISettingsStore _settings;
        readonly ThumbnailStore _thumbnails;
        int _nextForm;
        int _lastDrawnForm = -1;
        int _initFrames;
        ScreenForm _gridForm;

        public ConsolidatedViewer(PictureViewModel viewModel, PlaybackController playback, ISettingsStore settings,
            ThumbnailStore thumbnails)
        {
            _viewModel = viewModel;
            _playback = playback;
            _settings = settings;
            _thumbnails = thumbnails;
            _timer.Tick += TimerTick;
            _timer.Interval = 500; // only compares times; slower ticks save battery
            _timer.Enabled = true;
        }

        bool IsGridOpen => _gridForm != null;

        void TimerTick(object sender, EventArgs e)
        {
            if (_initFrames > 0)
            {
                _initFrames--;
                _playback.AdvanceImmediately();
            }

            if (_playback.CheckAutoResume()) SetFormsPaused(false);
            if (_playback.IsAdvanceDue) Navigate(() => _viewModel.GoForward(1), false);
            UpdateCountdown();
        }

        /// <summary>Moves to a picture and shows it on the next screen in turn.</summary>
        void Navigate(Action move, bool byUser)
        {
            move();
            if (_viewModel.CurrentPicture == null || _forms.Count == 0) return; // nothing found yet: try next tick

            ShowCurrentPictureOn(_nextForm);
            _nextForm = (_nextForm + 1) % _forms.Count;

            if (byUser)
            {
                _playback.OnUserNavigated();
                SetFormsPaused(true);
            }
            _playback.OnAdvanced();
        }

        void ShowCurrentPictureOn(int formIndex)
        {
            _forms[formIndex].ShowPicture(_viewModel.CurrentPicture); // loads in the background, draws when ready
            _lastDrawnForm = formIndex;
        }

        internal void HandleKeyCommand(Keys key, Keys modifiers, bool isRepeat)
        {
            if (IsGridOpen)
            {
                // The grid waits for a click; Tab or Esc closes it without choosing.
                if ((key == Keys.Tab || key == Keys.Escape) && !isRepeat) CloseThumbnailGrid();
                return;
            }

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
                case Keys.Tab:
                    if (!isRepeat) OpenThumbnailGrid();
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
            if (IsGridOpen) HideThumbnailGrid();
            _playback.ResumeManually();
            SetFormsPaused(false);
        }

        /// <summary>
        /// Shows every remembered thumbnail on the screen under the mouse, and holds the slideshow
        /// until one is clicked (or Tab/Esc closes the grid).
        /// </summary>
        void OpenThumbnailGrid()
        {
            if (_forms.Count == 0) return;
            ScreenForm form = FormUnderCursor();
            var grid = new ThumbnailGrid(_thumbnails);
            grid.PictureChosen += path => OnThumbnailChosen(form, path);

            _playback.HoldIndefinitely();
            SetFormsPaused(true);
            form.ShowOverlay(grid);
            _gridForm = form;
        }

        void OnThumbnailChosen(ScreenForm form, string path)
        {
            CloseThumbnailGrid();
            if (!_viewModel.JumpTo(path))
            {
                Log.Info("Chosen thumbnail's picture no longer exists: " + path);
                return;
            }
            ShowCurrentPictureOn(_forms.IndexOf(form));
        }

        /// <summary>Closes the grid and carries on in interaction mode (counting down from now).</summary>
        void CloseThumbnailGrid()
        {
            HideThumbnailGrid();
            _playback.ReleaseHold();
            SetFormsPaused(_playback.IsPaused);
        }

        void HideThumbnailGrid()
        {
            _gridForm?.HideOverlay();
            _gridForm = null;
        }

        ScreenForm FormUnderCursor()
        {
            Point cursor = Cursor.Position;
            ScreenForm under = _forms.Find(f => f.Bounds.Contains(cursor));
            if (under != null) return under;
            return _lastDrawnForm >= 0 ? _forms[_lastDrawnForm] : _forms[0];
        }

        /// <summary>
        /// Called on the UI thread once a picture is actually on screen. The thumbnail is written to
        /// disk on a worker thread; this method takes ownership of it.
        /// </summary>
        internal void RecordSeen(string path, Bitmap thumbnail)
        {
            Task.Run(() =>
            {
                using (thumbnail)
                {
                    try
                    {
                        _thumbnails.Record(path, thumbnail);
                    }
                    catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ExternalException)
                    {
                        Log.Error("Couldn't save the thumbnail for " + path, e);
                    }
                }
            });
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
            UpdateCountdown();
        }

        void UpdateCountdown()
        {
            TimeSpan? remaining = _playback.RemainingPause;
            foreach (ScreenForm form in _forms) form.SetCountdown(remaining);
        }

        internal void AddForm(ScreenForm screenForm)
        {
            _forms.Add(screenForm);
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
