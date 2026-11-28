using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Pictaurus
{
    /// <summary>
    /// Draws the file name and picture details in the top-left corner over a half-transparent
    /// black band, with a box for the editable description.
    /// </summary>
    internal class PictureInfoOverlay : IDisposable
    {
        const int Padding = 10;
        const int ColumnGap = 14;
        const int MinDescriptionWidth = 360;
        static readonly Color BandColor = Color.FromArgb(128, 0, 0, 0); // black at 50%
        static readonly Color LabelColor = Color.FromArgb(190, 190, 190);
        static readonly Color PlaceholderColor = Color.FromArgb(150, 150, 150);

        readonly Font _captionFont = new Font("Arial", 14f);
        readonly StringFormat _singleLine = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };

        public PictureInfoOverlay()
        {
            InfoFont = new Font("Arial", 11f);
        }

        /// <summary>The font of the detail lines (the description editor uses it too).</summary>
        public Font InfoFont { get; private set; }

        /// <summary>Where the description box was last drawn (panel coordinates), or Empty if there isn't one.</summary>
        public Rectangle DescriptionBounds { get; private set; }

        public void Draw(Graphics g, Size area, string caption, PictureDetails details, string statusMessage, bool editing)
        {
            DescriptionBounds = Rectangle.Empty;
            float lineHeight = InfoFont.GetHeight(g) * 1.3f;
            var lines = details == null
                ? new List<KeyValuePair<string, string>>()
                : PictureDetailsText.Lines(details, CultureInfo.CurrentCulture);
            bool showDescription = details != null && details.CanEditDescription;

            // Measure: the label column, the widest value, and the caption.
            float labelWidth = 0, valueWidth = 0;
            foreach (var line in lines)
            {
                labelWidth = Math.Max(labelWidth, g.MeasureString(line.Key, InfoFont).Width);
                valueWidth = Math.Max(valueWidth, g.MeasureString(line.Value, InfoFont).Width);
            }
            if (showDescription)
            {
                labelWidth = Math.Max(labelWidth, g.MeasureString("Description", InfoFont).Width);
                valueWidth = Math.Max(valueWidth, Math.Max(MinDescriptionWidth,
                    g.MeasureString(details.Description ?? "", InfoFont).Width + 12));
            }
            SizeF captionSize = g.MeasureString(caption, _captionFont);
            float valueX = Padding + labelWidth + ColumnGap;
            float width = Math.Max(captionSize.Width, lines.Count > 0 || showDescription ? labelWidth + ColumnGap + valueWidth : 0);
            width = Math.Min(width + Padding * 2, area.Width);
            valueWidth = Math.Max(40, Math.Min(valueWidth, width - valueX - Padding));

            int rows = lines.Count + (showDescription ? 1 : 0) + (string.IsNullOrEmpty(statusMessage) ? 0 : 1);
            float height = Padding + captionSize.Height + rows * lineHeight + Padding;

            using (var band = new SolidBrush(BandColor))
            {
                g.FillRectangle(band, 0, 0, width, height);
            }

            float y = Padding;
            g.DrawString(caption, _captionFont, Brushes.White, Padding, y);
            y += captionSize.Height + 2;

            using (var labelBrush = new SolidBrush(LabelColor))
            {
                foreach (var line in lines)
                {
                    g.DrawString(line.Key, InfoFont, labelBrush, Padding, y);
                    g.DrawString(line.Value, InfoFont, Brushes.White, valueX, y);
                    y += lineHeight;
                }

                if (showDescription)
                {
                    g.DrawString("Description", InfoFont, labelBrush, Padding, y);
                    var box = Rectangle.Round(new RectangleF(valueX - 4, y - 3, valueWidth + 8, lineHeight));
                    DescriptionBounds = box;
                    if (!editing)
                    {
                        using (var border = new Pen(Color.FromArgb(140, 140, 140)))
                        {
                            g.DrawRectangle(border, box);
                        }
                        bool empty = string.IsNullOrEmpty(details.Description);
                        using (var text = new SolidBrush(empty ? PlaceholderColor : Color.White))
                        {
                            g.DrawString(empty ? "Click to add a description" : details.Description, InfoFont, text,
                                new RectangleF(valueX, y, valueWidth, lineHeight), _singleLine);
                        }
                    }
                    y += lineHeight;
                }
            }

            if (!string.IsNullOrEmpty(statusMessage))
            {
                using (var warning = new SolidBrush(Color.FromArgb(255, 160, 140)))
                {
                    g.DrawString(statusMessage, InfoFont, warning, new RectangleF(Padding, y, width - Padding * 2, lineHeight),
                        _singleLine);
                }
            }
        }

        public void Dispose()
        {
            _captionFont.Dispose();
            InfoFont.Dispose();
            _singleLine.Dispose();
        }
    }
}
