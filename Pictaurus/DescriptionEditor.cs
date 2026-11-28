using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>
    /// Edits a picture's description in place. A text box opens over the description box; the new
    /// text is written to the file when the box loses focus. Enter moves focus away (saving it),
    /// and Esc cancels.
    /// </summary>
    internal class DescriptionEditor
    {
        readonly TextBox _box;
        string _path;
        PictureDetails _details;

        public DescriptionEditor(Control host, Font font)
        {
            _box = new TextBox
            {
                Visible = false,
                Font = font,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(28, 28, 28),
                ForeColor = Color.White,
            };
            _box.KeyDown += OnKeyDown;
            _box.TextChanged += (s, e) => { if (IsEditing) Typing?.Invoke(); };
            _box.LostFocus += (s, e) => End(commit: true);
            host.Controls.Add(_box);
        }

        /// <summary>Raised when editing starts (the slideshow should hold).</summary>
        public event Action Started;

        /// <summary>Raised as the user types (it counts as interaction).</summary>
        public event Action Typing;

        /// <summary>Raised when editing ends, saved or not (redraw, carry on).</summary>
        public event Action Ended;

        public bool IsEditing { get; private set; }

        /// <summary>Shown under the details if the last save failed; cleared for the next picture.</summary>
        public string StatusMessage { get; set; }

        public void Begin(string path, PictureDetails details, Rectangle bounds)
        {
            if (IsEditing) return;
            _path = path;
            _details = details;
            IsEditing = true;
            StatusMessage = null;
            Started?.Invoke();

            _box.Text = details.Description ?? "";
            _box.Bounds = new Rectangle(bounds.X, bounds.Y, bounds.Width, Math.Max(bounds.Height, _box.PreferredHeight));
            _box.Visible = true;
            _box.BringToFront();
            _box.Focus();
            _box.SelectAll();
        }

        /// <summary>Finishes any edit in progress, saving it (used when the picture or mode changes).</summary>
        public void Finish()
        {
            End(commit: true);
        }

        void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true; // no beep
                End(commit: e.KeyCode == Keys.Enter);
            }
        }

        void End(bool commit)
        {
            if (!IsEditing) return;
            IsEditing = false; // first: hiding the box moves focus, which calls End again

            string text = _box.Text.Trim();
            Form form = _box.FindForm();
            _box.Visible = false;
            if (form != null) form.ActiveControl = null; // don't leave focus on a button

            if (commit && text != (_details.Description ?? "")) Save(text);
            Ended?.Invoke();
        }

        void Save(string text)
        {
            try
            {
                PhotoDescription.Write(_path, text);
                _details.Description = text;
                Log.Info("Saved description for " + _path);
            }
            catch (Exception e) when (e is COMException || e is IOException || e is UnauthorizedAccessException
                || e is ArgumentException || e is InvalidCastException)
            {
                Log.Error("Couldn't save the description of " + _path, e);
                StatusMessage = "Couldn't save the description (the file may be read-only). Details are in the log.";
            }
        }
    }
}
