using System;
using System.Windows.Forms;

namespace Pictaurus
{
    /// <summary>Wraps a raw window handle (such as the /c:HWND owner) for use as a dialog owner.</summary>
    internal class Win32Window : IWin32Window
    {
        public Win32Window(IntPtr handle)
        {
            Handle = handle;
        }

        public IntPtr Handle { get; private set; }
    }
}
