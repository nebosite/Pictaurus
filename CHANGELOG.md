# Changelog

Newest release first. The app shows this list when you click the version in the
lower-right corner. Keep the newest heading in step with
`Pictaurus/Properties/AssemblyInfo.cs` (a unit test checks).

## 2.1.1 - 2026-11-30
- Moving through pictures with the arrow keys now pauses for 2 minutes, the same as Space (it was 8 seconds).

## 2.1.0 - 2026-11-28
- While paused, the file name now sits on a see-through dark band, with the date taken, GPS location, size on disk and resolution underneath.
- Type a description for a JPEG or TIFF photo right there. It's saved into the photo itself (the standard EXIF description that other apps read) without changing the picture.
- The picture's name and details hide along with the X and ? buttons, now after 10 seconds without a mouse move, click, tap or key press. They stay up while you type a description.
- Help now offers an email address for feedback (pictaurus@thejcrew.net), as well as GitHub.

## 2.0.0 - 2026-11-28
- Press Tab to see thumbnails of the last 200 pictures you've seen, and click one to show it again.
- The Resume button counts down (mm:ss) to when the slideshow carries on by itself.
- Pictures change without flashing or flicker.
- Click or tap a picture to pause and show the buttons. Touch screens can now exit with the X button.
- The X and ? buttons hide after 15 seconds and come back whenever you move the mouse, click, tap, or press a key.
- Press I or ?, or the ? button, for help.
- The version and date appear in the lower-right corner for 15 seconds after starting.
- Pictures load in the background, so slow network or OneDrive folders no longer freeze the screen.
- Photos are no longer locked while they're on screen, and memory use stays steady over long runs.
- Each screen captions its own picture, and copying (C) copies the full-resolution picture from the right screen.
- Up/Down browse a folder in name order without changing the Left/Right history.
- Handles high-DPI and mixed-DPI monitors, monitors left of or above the main one, very long paths, and docking or undocking.
- Supports .jpeg, .jpe, .gif, .tif and .tiff, as well as .jpg, .png and .bmp.
- Settings live in a fixed place, so upgrades no longer lose them. Older settings are carried over automatically.
- Problems go to a log file (%LocalAppData%\Pictaurus\log.txt) instead of error pop-ups.
- Pausing with P now lasts 30 minutes (previously 2 hours).
- Right-click > Configure on Pictaurus.scr opens Settings, as Windows expects (it used to start the slideshow).
- New Windows installer (MSI), published on GitHub Releases.
- Needs .NET Framework 4.8.1 (built into Windows 11), and runs natively on x64 and ARM64.

## 1.0.2 - 2025-12-13
- Larger caption text, smoother slideshow, and corrected pause timing.
- Earlier 1.0 releases (2017-2020) added the multi-monitor slideshow, the keyboard controls,
  pausing, EXIF photo rotation, copy to clipboard, and remembering recently seen pictures.
