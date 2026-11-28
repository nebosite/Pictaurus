using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Pictaurus
{
    /// <summary>
    /// Entry point. Windows runs a screensaver with /s (show), /p HWND (preview inside the
    /// control panel), or /c (configure). /d is a debug mode with two small windows.
    /// </summary>
    static class Program
    {
        static readonly TimeSpan AdvanceInterval = TimeSpan.FromSeconds(5);

        [STAThread]
        static void Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Log.Error("Unhandled UI-thread exception", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Error("Fatal unhandled exception", e.ExceptionObject as Exception);
            Log.Info("Pictaurus starting with args: " + string.Join(" ", args));

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            CommandLine commandLine = CommandLine.Parse(args);
            var settings = new RegistrySettingsStore();
            settings.MigrateFromLegacy();

            switch (commandLine.Mode)
            {
                case ScreenSaverMode.Configure:
                    RunConfigure(settings, commandLine.WindowHandle);
                    break;
                case ScreenSaverMode.Preview:
                    RunPreview(settings, commandLine.WindowHandle);
                    break;
                case ScreenSaverMode.Debug:
                    RunDebug(settings);
                    break;
                case ScreenSaverMode.ScreenSaver:
                    RunScreenSaver(settings);
                    break;
                default:
                    Log.Error("Can't act on arguments: " + string.Join(" ", args));
                    break;
            }
        }

        static ConsolidatedViewer CreateViewer(ISettingsStore settings)
        {
            var repository = new PictureRepository(new FileSystem());
            repository.StartScan(settings.LoadFolders());
            var viewModel = new PictureViewModel(repository, settings.LoadRecentPictures());
            var clock = new SystemClock();
            var playback = new PlaybackController(clock, AdvanceInterval);
            var thumbnails = new ThumbnailStore(ThumbnailStore.DefaultDirectory, clock);
            thumbnails.Load();
            return new ConsolidatedViewer(viewModel, playback, settings, thumbnails, clock);
        }

        static void RunConfigure(ISettingsStore settings, IntPtr owner)
        {
            using (var form = new SettingsForm(settings))
            {
                if (owner == IntPtr.Zero) form.ShowDialog();
                else form.ShowDialog(new Win32Window(owner));
            }
        }

        static void RunPreview(ISettingsStore settings, IntPtr previewWindow)
        {
            ConsolidatedViewer viewer = CreateViewer(settings);
            var form = new ScreenForm(previewWindow, viewer);
            form.Shown += (s, e) => viewer.Init(); // the form registers itself with the viewer on Load
            Application.Run(form);
        }

        static void RunScreenSaver(ISettingsStore settings)
        {
            ConsolidatedViewer viewer = CreateViewer(settings);
            foreach (Screen screen in Screen.AllScreens)
            {
                new ScreenForm(screen.Bounds, viewer, topMost: true).Show();
            }
            viewer.Init();

            // Docking, undocking or changing resolution leaves the windows at stale bounds: just exit.
            EventHandler onDisplayChange = (s, e) =>
            {
                Log.Info("Display settings changed; exiting");
                viewer.SaveState();
                Application.Exit();
            };
            SystemEvents.DisplaySettingsChanged += onDisplayChange;
            try
            {
                Application.Run();
            }
            finally
            {
                SystemEvents.DisplaySettingsChanged -= onDisplayChange;
            }
        }

        /// <summary>Two small windows on a secondary monitor (or the primary if there's only one).</summary>
        static void RunDebug(ISettingsStore settings)
        {
            Screen screen = Array.Find(Screen.AllScreens, s => !s.Primary) ?? Screen.PrimaryScreen;
            Rectangle area = screen.Bounds;
            ConsolidatedViewer viewer = CreateViewer(settings);

            new ScreenForm(new Rectangle(area.X + area.Width / 4, area.Y + area.Height / 8, area.Width / 3, area.Height / 3), viewer, topMost: false).Show();
            new ScreenForm(new Rectangle(area.X + area.Width / 4, area.Y + area.Height / 2, area.Width / 3, area.Height / 3), viewer, topMost: false).Show();

            viewer.Init();
            Application.Run();
        }
    }
}
