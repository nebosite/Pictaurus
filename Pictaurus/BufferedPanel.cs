using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>
    /// A panel that paints each frame into an off-screen buffer and copies it to the screen in
    /// one step, so changing pictures never shows a cleared background, a half-drawn image, or
    /// a caption appearing after the picture.
    /// </summary>
    internal class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.AllPaintingInWmPaint   // no separate background erase
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw, true);
        }
    }
}
