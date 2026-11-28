using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>
    /// A simple read-only text window with a web link and an OK button, used for help and for
    /// the release notes. Always on top, so it shows above the full-screen slideshow.
    /// </summary>
    internal class InfoDialog : Form
    {
        readonly string _url;

        public InfoDialog(string title, string body, string linkText, string url, bool monospace = false)
        {
            _url = url;
            Text = title;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(680, 520);
            MinimumSize = new Size(400, 300);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            TopMost = true;
            Font = new Font("Segoe UI", 11F);

            var text = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                WordWrap = true,
                BorderStyle = BorderStyle.None,
                BackColor = SystemColors.Window,
                Dock = DockStyle.Fill,
                Text = body.Replace("\r\n", "\n").Replace("\n", "\r\n"),
                TabStop = false,
            };
            if (monospace) text.Font = new Font("Consolas", 11F); // keeps the help's key column aligned
            var textHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14), BackColor = SystemColors.Window };
            textHost.Controls.Add(text);

            var link = new LinkLabel { Text = linkText, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            link.LinkClicked += (s, e) => OpenLink();
            var ok = new Button { Text = "OK", Dock = DockStyle.Right, Width = 100, DialogResult = DialogResult.OK };
            var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(14, 10, 14, 10) };
            footer.Controls.Add(link);
            footer.Controls.Add(ok);

            Controls.Add(textHost);
            Controls.Add(footer);
            AcceptButton = ok;
            CancelButton = ok;
            ActiveControl = ok;
        }

        /// <summary>True if the user opened the web link (the caller may then get out of the way of the browser).</summary>
        public bool LinkOpened { get; private set; }

        void OpenLink()
        {
            try
            {
                Process.Start(new ProcessStartInfo(_url) { UseShellExecute = true });
                LinkOpened = true;
                Close();
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            {
                Log.Error("Couldn't open " + _url, e);
            }
        }
    }
}
