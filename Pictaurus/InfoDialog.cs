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
        /// <summary>A window whose footer sentence links to one or more web or email addresses.</summary>
        public InfoDialog(string title, string body, string linkText, DialogLink[] links, bool monospace = false)
        {
            Text = title;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(760, 540);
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
            link.Links.Clear();
            foreach (DialogLink target in links)
            {
                int start = linkText.IndexOf(target.Text, StringComparison.Ordinal);
                if (start >= 0) link.Links.Add(start, target.Text.Length, target.Url);
            }
            link.LinkClicked += (s, e) => OpenLink((string)e.Link.LinkData);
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

        /// <summary>True if the user opened a link (the caller may then get out of the way of the browser or mail app).</summary>
        public bool LinkOpened { get; private set; }

        void OpenLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                LinkOpened = true;
                Close();
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            {
                Log.Error("Couldn't open " + url, e);
                MessageBox.Show(this, "Windows couldn't open " + url + ". Is a browser or mail app set up?", Text);
            }
        }
    }
}
