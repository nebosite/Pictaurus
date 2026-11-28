using System;

namespace Pictaurus
{
    /// <summary>
    /// Parses the Windows screensaver arguments. Windows sends /s, /c, /c:HWND, /p HWND,
    /// sometimes /p:HWND, and nothing at all for "Configure". /d is Pictaurus's own debug mode.
    /// </summary>
    internal class CommandLine
    {
        public ScreenSaverMode Mode { get; private set; }

        /// <summary>The preview window (/p) or the owner window (/c). Zero when not given.</summary>
        public IntPtr WindowHandle { get; private set; }

        CommandLine(ScreenSaverMode mode, IntPtr windowHandle)
        {
            Mode = mode;
            WindowHandle = windowHandle;
        }

        public static CommandLine Parse(string[] args)
        {
            // No arguments is Windows' "Configure" (right-click the .scr); the slideshow always gets /s.
            if (args == null || args.Length == 0) return new CommandLine(ScreenSaverMode.Configure, IntPtr.Zero);

            string first = args[0].Trim().ToLowerInvariant();
            string handleText = null;
            int colon = first.IndexOf(':');
            if (colon >= 0)
            {
                handleText = first.Substring(colon + 1);
                first = first.Substring(0, colon);
            }
            else if (args.Length > 1)
            {
                handleText = args[1];
            }

            IntPtr handle = ParseHandle(handleText);
            switch (first.TrimStart('/', '-'))
            {
                case "c":
                    return new CommandLine(ScreenSaverMode.Configure, handle);
                case "p":
                    var mode = handle == IntPtr.Zero ? ScreenSaverMode.Invalid : ScreenSaverMode.Preview;
                    return new CommandLine(mode, handle);
                case "d":
                    return new CommandLine(ScreenSaverMode.Debug, IntPtr.Zero);
                default:
                    return new CommandLine(ScreenSaverMode.ScreenSaver, IntPtr.Zero);
            }
        }

        static IntPtr ParseHandle(string text)
        {
            long value;
            if (string.IsNullOrWhiteSpace(text) || !long.TryParse(text.Trim(), out value) || value <= 0) return IntPtr.Zero;
            return new IntPtr(value);
        }
    }
}
