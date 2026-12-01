# Pictaurus fix plan

Source: a code review on 2026-11-28 by two reviewers (correctness/testability
and Windows compatibility), spot-checked against the code. Items marked
**(verified)** were confirmed by reading the code. Work top to bottom. Each fix
follows the CLAUDE.md ethic: write a failing test, fix the code, then run
`/verify`, then commit.

## Phase 0: Safety net (do first)

- [x] **0.1 Create `Pictaurus.Tests`.** SDK-style project, `net472`, MSTest,
      with a `ProjectReference` to the app project. Add
      `InternalsVisibleTo("Pictaurus.Tests")`, because most classes are
      internal. Add the project to the solution. Confirm that `dotnet test`
      runs one trivial test.
- [x] **0.2 Add a global exception handler.** Use `Application.ThreadException`
      and `AppDomain.UnhandledException` to log to
      `%LocalAppData%\Pictaurus\log.txt`, so failures stop being swallowed or
      shown as dialogs.
- [x] **0.3 Add a simple `Log` class.** It replaces the `MessageBox` and empty
      catches used for errors today.
      *Done notes:* the app project's default platform moved from x86 to
      AnyCPU (`Prefer32Bit=false`) so the 64-bit test host can load it. That
      exposed 1.12's `(int)msg.WParam` overflow as an instant crash on 64-bit,
      so the cast was fixed in this phase. `PanelAction`'s empty catch is left
      for 1.13.

## Phase 1: Crashes and correctness bugs

- [x] **1.1 Fix the out-of-range index in `GoForward`.** `<=` should be `<`
      (`PictureViewModel.cs:76`). It throws when there is no picture yet, for
      example at first start on an empty or slow folder. **(verified)**
- [x] **1.2 Fix the pause regression in the uncommitted `ConsolidatedViewer`
      change.** After a soft or hard pause auto-resumes, `_resumeSeconds` stays
      at 120 or 7200 s, so the next arrow-key press pauses for 2 minutes or 2
      hours. Reset the dwell inside `Resume()`, and make
      `DEFAULT_DWELL_SECONDS` a `const`. **(verified)**
- [x] **1.3 Measure pause duration from when the pause began, not from
      `lastTurn`.** `Resume()` should also schedule the next change one full
      interval ahead, so the picture doesn't flip immediately.
- [x] **1.4 Guard `GoUp` and `GoDown` against an empty history.** Also decide
      whether Up/Down should overwrite history, because today Left can't
      return to the original picture.
- [x] **1.5 Make Ctrl+C copy the right monitor's picture.** It currently copies
      the next monitor's picture and crashes if that bitmap is null or the
      clipboard is locked.
- [x] **1.6 Make the overlay label show the picture on its own form.** It
      currently shows `viewModel.CurrentPicture`, which can be another
      monitor's picture, or null.
- [x] **1.7 Skip zero-size panels in `DrawMe`, and clamp the scaled size to at
      least 1×1** (needed for extreme panoramas).
- [x] **1.8 Make the picture-folder scan robust.** Wrap each directory in its
      own try/catch so one unreadable folder doesn't abort the whole tree, and
      skip reparse points to avoid junction loops. Log errors instead of
      calling `MessageBox` from a pool thread. **(verified)**
- [x] **1.9 Fix the recent-pictures hints.** Check `File.Exists` before adding
      a hint (this fixes the TODO "moved folder still loads old pictures"
      bug). Make the lookup case-insensitive, and sort each folder's pictures
      by name. **(verified)**
- [x] **1.10 Lock `PictureFolder` reads, and use `Picture.Index`.** The UI
      thread currently races the scan threads, and `FindIndex` is O(n).
- [x] **1.11 Fix argument parsing.** Handle `/p:hwnd`, `/c:hwnd`, and a
      missing or bad hwnd. Use `TryParse` and `ToLowerInvariant`, and only
      start the repository scan in viewer modes, not for `/c`.
- [x] **1.12 Fix keyboard modifiers.** Read `Control.ModifierKeys` instead of
      tracking key up/down (a lost key-up leaves Shift "stuck"). Remove the
      `(int)msg.WParam` cast, which can overflow on 64-bit. Ignore auto-repeat
      on Space and P.
- [x] **1.13 Narrow `PanelAction`'s catch-all to expected image-load errors.**
- [x] **1.14 Delete the dead `ObservableList<T>` from `SettingsForm.cs`.**

*Phase 1 done notes:*
- 1.3: when a pause **times out**, the next picture comes right away (it has
  already been on screen for the whole pause). A **manual** resume (Space or
  the Resume button) waits a full interval. The rules live in
  `PlaybackController` and are covered by tests.
- 1.4: per D4, Up/Down browse from the current picture and never modify
  history. Left/Right still walk the history.
- 1.10: deviation. Pictures are kept **sorted by name** (1.9), so an index
  stored on `Picture` would go stale when pictures are inserted.
  `PictureFolder` uses a binary search under a lock instead, and
  `Picture.Index` is removed.
- 1.11: `/p` without a usable handle logs and exits instead of crashing. `/c`
  uses the `/c:HWND` owner window.
- `Settings.cs` (static, read the registry in a static constructor) is
  replaced by `ISettingsStore`/`RegistrySettingsStore`. It still uses the
  legacy versioned key; 3.5 moves it.
- 2.1 is partly done early: `DrawMe` now disposes its `Graphics`.

## Phase 2: Resource leaks and image loading

- [x] **2.1 Dispose `Graphics.FromHwnd` in `DrawMe`** (it leaks a GDI handle on
      every paint), or draw with `e.Graphics`. The same applies to the error
      bitmap in `ScreenForm`. **(verified)**
- [x] **2.2 Load images without locking the file.** Read the file into a
      `MemoryStream`, then force a full decode, so corrupt files fail at load
      time rather than at draw time. **(verified)**
- [x] **2.3 Decode once to screen size and cache the result.** Today a full-size
      rescale runs on every paint, which risks running out of memory on huge
      photos. Load the image on a worker thread and prefetch the next one.
- [x] **2.4 Extract the EXIF-orientation mapping into a testable static
      method, and test cases 1–8.**

*Phase 2 done notes:*
- `ImageLoader` reads the whole file into memory, so the file is never
  locked. It decodes with validation, scales to the screen size, then applies
  the EXIF rotation to the small copy. Failures surface as
  `ImageLoadException`, which is logged and shown as the red error panel.
- Each `ScreenForm` loads on a worker thread and keeps only its screen-sized
  bitmap. A stale result (superseded by a newer request) is discarded and
  disposed. Paints are now a straight blit with no per-paint rescale. Copying
  with C reloads the full-resolution picture.
- **Prefetch was not done** (YAGNI): the old picture stays on screen until the
  new one is decoded, so loading time is never visible as a gap.
- Measured on `/d`: across 60 rapid navigations the GDI objects stayed at
  36–37, and private memory returned to about 66 MB after GC.

## Phase 3: Windows device compatibility

- [x] **3.1 Make the app DPI-aware.** Add an `app.manifest` with PerMonitorV2,
      and set `EnableWindowsFormsHighDpiAutoResizing`. Without this, scaled
      (125–200%) or mixed-DPI monitors may be only partly covered or blurry.
- [x] **3.2 Fix form placement.** Set `StartPosition = Manual` and
      `TopMost = true`, and set `Bounds` after the handle exists. Test with a
      monitor to the left of or above the primary (negative coordinates).
- [x] **3.3 Fix preview mode.** Use a real `RECT` struct for `GetClientRect`,
      clear `WS_POPUP`, and show the form. Consider a lightweight preview
      instead of a full scan.
- [x] **3.4 Exit on `DisplaySettingsChanged`** (when a laptop is docked or
      undocked mid-run).
- [x] **3.5 Store settings under a fixed key.** `UserAppDataRegistry` includes
      the assembly version, so every version bump silently wipes the settings.
      Move to `HKCU\Software\Pictaurus` (store folders as a multi-string value,
      filter empty entries, and migrate the old values once), or to a JSON
      file in `%AppData%`.
- [x] **3.6 Handle OneDrive and network folders.** Skip or defer
      Files-On-Demand placeholders (`RECALL_ON_DATA_ACCESS`) and offline
      shares, so they don't stall the UI thread. Enable long-path support in
      `app.config`.
- [x] **3.7 Widen the image formats.** Add `.jpeg`, `.jpe`, `.gif`, `.tif`,
      and `.tiff` now. HEIC and WebP (phone photos) would need WIC decoding
      through installed codecs, which is a separate decision and is listed
      under Decisions needed.
- [x] **3.8 Fix packaging.** Retarget to .NET Framework 4.8, which ships with
      every Windows 10 (1903+) and 11 machine. Build AnyCPU with
      `Prefer32Bit=false`, so ARM64 and x64 run natively. Add a post-build
      step that produces `Pictaurus.scr`, and update the README deploy steps.
      Drop the unused `Facebook` package.
- [x] **3.9 Save power on battery.** Lengthen the 200 ms timer tick, and cap
      the 2-hour hard pause (an OLED burn-in risk).

*Phase 3 done notes:*
- 3.1: DPI awareness is `PerMonitorV2`, set in `app.config` (the documented
  WinForms 4.7+ way), with a Windows 10/11 `supportedOS` entry in
  `app.manifest`. **Not checkable on this machine** (one 4K monitor at 100%).
  Manual check: run `/s` on a scaled laptop and on a mixed-DPI desk setup, and
  confirm every monitor is fully covered.
- 3.2: windows use `StartPosition=Manual`, and `TopMost` in `/s` only. Bounds
  are re-applied on Shown and on `DpiChanged`. Manual check: a monitor at
  negative coordinates.
- 3.3: preview uses a real `RECT`, clears `WS_POPUP`, and initializes on
  Shown. Verified by hosting it in a 152×112 window: the photo draws and the
  process exits when the host closes.
- 3.5: settings live in `HKCU\Software\Pictaurus` as multi-string values. The
  newest `Mightybits\Pictaurus\<version>` key is migrated once and left in
  place. Verified on this machine: the folders and 30 recents migrated.
- 3.6: no files are skipped. Phase 2's background loading already stops
  OneDrive and network files from blocking the UI, and skipping cloud-only
  placeholders would hide whole OneDrive libraries. Long paths are enabled
  explicitly in `app.config`, plus `longPathAware` in the manifest. Verified
  by driving the real exe against a picture at a 353-character path. The test
  host can't run that test because it uses legacy path handling.
- 3.8: the app is now an SDK-style project targeting **net481** (decision
  D3). The reference assemblies come from NuGet, so no targeting pack is
  needed. The build is AnyCPU with `Prefer32Bit=false`, and a post-build step
  writes `Pictaurus.scr` and `Pictaurus.scr.config`. The x86 solution
  platforms and the Facebook package are removed, and the README is updated.
- 3.9: the timer tick is now 500 ms, and the hard pause is capped at 30
  minutes.
- D1: tapping or clicking a picture enters interaction mode: a 2-minute soft
  pause showing the caption and the Resume and Close buttons. Those buttons
  are touch-sized (44 px at 100%, and they scale with DPI). Close is always
  visible, as it was before. Verified with real injected **touch** input
  (`InjectTouchInput`): a tap entered interaction mode, and tapping X exited
  with code 0.

## Phase 4: Testability refactors (do alongside the phases above)

*Done alongside Phases 1–3:* all five seams exist (`IStateStore` is named
`ISettingsStore`), and all ten tests below are written, along with others.
106 tests in total.

Introduce these seams only as tests need them:

- `ArgumentParser.Parse(string[])` returns the mode and hwnd (1.11).
- `PlaybackController` holds the pure pause, resume, and dwell logic, using
  an `IClock` (1.2, 1.3).
- `IPictureSource` is injected into `PictureViewModel`, replacing the
  singleton (1.1, 1.4).
- `IFileSystem` is used for the scan (1.8, 1.9).
- `IStateStore` wraps the registry (3.5).

Tests to write first, in order:
1. GoForward with an empty repository
2. Back/forward clamping
3. Up/down at folder edges
4. Recent-pictures save/load, skipping missing files
5. Settings round-trip
6. Argument parser variants
7. EXIF mapping
8. Auto-resume resets the dwell
9. Resume schedules the next change
10. Scan skips unreadable folders and dedupes by case

## Decisions (owner) — all resolved and applied

- **D1. Exit behaviour.** Today the saver exits only on Esc or the Close
  button, which is deliberate so you can browse photos. On touch-only tablets
  there is no way out at all. How to fix:  any interaction should already cause the buttonClose button to appear, and the user can tap this to exit.  Verify that a touch will put the app into a user interaction mode, and that the buttonClose button is visible and active in interaction mode. 
- **D2. HEIC/WebP support** through WIC: worth it? It depends on whether the
  Store codecs are installed on each machine.  My Decision: not worth it. 
- **D3. Stay on .NET Framework 4.8** (recommended: built into Windows, no
  install needed) or move to .NET 8 (self-contained, about 60–150 MB, and
  slower to start).  My decision: Advance to the latest version that we can expect to come with windows 11. 
- **D4. Should Up/Down folder navigation rewrite history** (1.4)?  My decision:  Up and down should not rewrite history.  

## Phase 5: Owner feature requests (2026-11-28)

- [x] **5.1 Countdown on the Resume button.** It reads "Resume mm:ss",
      rounded up so it never shows 00:00 early, and shows plain "Resume"
      during the open-ended thumbnail hold. The slideshow resumes only when
      the countdown expires (`PlaybackController.RemainingPause` and
      `CheckAutoResume` share the same `_resumeAt`). Verified live: it read
      00:08, then 00:05, then resumed and the button was hidden.
- [x] **5.2 Off-screen rendering.** `BufferedPanel` (double-buffered) paints
      background, picture and caption in one composed frame. All
      `Graphics.FromHwnd` drawing is removed. A frame-capture probe during
      rapid picture changes counted 17 blank frames in 192 on the previous
      build, and 0 in 192 now.
- [x] **5.3 Thumbnail history and Tab grid.** `ThumbnailStore` keeps the last
      200 pictures **shown**, changed from 500 at the owner's request (recorded when a picture reaches the screen, so
      Up/Down count), de-duplicated case-insensitively to the latest sighting.
      It is persisted as 160 px JPEGs plus `index.tsv` in
      `%LocalAppData%\Pictaurus\Thumbnails`. Tab opens `ThumbnailGrid` on the
      screen under the mouse (newest first) and holds the slideshow
      indefinitely. Clicking a thumbnail appends that picture to the history
      and moves the cursor there, then carries on in interaction mode
      (2 minutes). Tab or Esc closes the grid without choosing, and the
      Resume button also closes it. Preview mode records nothing. Verified
      live: the grid opened, clicking item 3 showed that picture and made it
      the newest entry, and the thumbnails were still there after a restart.

## Phase 6: Version, auto-hiding buttons, help (2026-11-28)

- [x] **6.1 Versioning.** The version is now 2.0.0. `CHANGELOG.md` (repo
      root) is embedded in the app and is the single list of changes. A unit
      test fails if its newest heading disagrees with `AssemblyInfo.cs`. The
      lower-right badge reads "Pictaurus 2.0.0 · 2026-11-28" for 15 seconds
      after start-up, and clicking it opens the release notes.
- [x] **6.2 Auto-hiding X.** The X (and ?) buttons hide after 15 seconds and
      come back on any interaction: mouse movement of more than 3 px, a click,
      a tap, or any key. (`TimedVisibility` is unit-tested.)
- [x] **6.3 Help.** The ? button left of X, or the I / ? keys, open a help
      window with the controls and a link to the GitHub issues page for ideas
      and bug reports. Opening the link from the full-screen screensaver exits
      Pictaurus, so the browser isn't hidden behind it. The slideshow is held
      while a help or release-notes window is open. The keyboard filter now
      ignores keys aimed at dialogs, so Esc closes the dialog, not the app.
      Verified live by posting messages to the app's own windows (badge click,
      I, ?, the ? button, Esc/Enter in dialogs). Opening the link itself was
      not exercised, to avoid launching a browser on the owner's machine.

## Phase 7: Picture details and feedback email (2026-11-28), version 2.1.0

- [x] **7.1 Details under the file name.** While the caption is visible
      (paused or interaction mode), a band of 50% black holds the file name,
      date taken (EXIF; "File date" when the camera didn't record one), GPS
      location, size on disk, and resolution (full size, upright).
      `PictureInfoOverlay` draws it; `ExifReader` and `PictureDetailsText` are
      unit-tested.
- [x] **7.2 Editable description** (JPEG/TIFF only; PNG, BMP and GIF can't
      store one). Clicking the description box opens a text box over it.
      Losing focus saves; Enter moves focus away (saving); Esc cancels. The
      slideshow holds while typing. The text is written through the Windows
      property system (System.Title, which is EXIF ImageDescription), the same
      path Explorer uses. A test proves the write changes **no pixels**. A
      failed save (for example, a read-only file) shows a message in the band
      and is logged.
      *Design note:* a WinForms TextBox can't have a half-transparent
      background, so the box is drawn on the band and becomes a real
      (opaque, dark) text box only while you edit.
- [x] **7.3 Feedback email.** The help footer reads "Ideas or bugs? Tell us
      on GitHub or email pictaurus@thejcrew.net"; the email link opens a new
      mail with the subject "Pictaurus feedback".
      Verified live with an isolated test photo (the owner's settings and
      thumbnails were backed up and restored): the band, the details, clicking
      to edit, typing, and Enter saving into the file's EXIF description.
- [x] **7.4 Details hide with the X button, after 10 seconds.** The file name
      and details band, and the X and ? buttons, now share one timer
      (`ChromeVisibility`, unit-tested). They hide 10 seconds after the last
      mouse move, click, tap, or key press, including typing in the
      description box. They never hide while a description is being edited.
      The version badge keeps its own 15 seconds.
      Live note: the owner was using the mouse throughout the check, which
      correctly kept everything visible, so the hide itself was confirmed
      by the unit tests rather than on screen.
- [x] **7.5 Arrow keys pause like Space.** Navigating by hand now starts the
      same 2-minute pause (it was 8 seconds). A pause already running (such as
      P's 30 minutes) restarts at its own length instead of toggling off.
