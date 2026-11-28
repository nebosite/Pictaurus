# Pictaurus — project guide for Claude

Pictaurus is a Windows screensaver (WinForms, .NET Framework 4.8.1, SDK-style AnyCPU project) whose North
Star is **helping the owner view and interact with a very large personal photo
collection**. It runs unattended on several different Windows 10/11 machines,
so a crash, a hang, or a memory leak is a real failure. There is no one around
to click "OK" on an exception dialog.

The plan of record for fixes lives in [docs/PLAN.md](docs/PLAN.md). Check it
before starting work, and tick items off there as they land.

## Layout

| Path | What it is |
|---|---|
| `Pictaurus/Program.cs` | Entry point and composition root (wires the classes below) |
| `Pictaurus/CommandLine.cs` | Parses `/s`, `/p <hwnd>`, `/p:hwnd`, `/c[:hwnd]`, `/d` |
| `Pictaurus/ScreenForm.cs` | One borderless form per monitor (or the preview child); async picture loading, input |
| `Pictaurus/ConsolidatedViewer.cs` | Coordinates all screens: round-robin advance, key commands, drawing |
| `Pictaurus/PlaybackController.cs` | Pure pause/resume/dwell timing rules (uses `IClock`) |
| `Pictaurus/PictureViewModel.cs` | Navigation: Left/Right through history, Up/Down within a folder |
| `Pictaurus/PictureRepository.cs` | Background scan of the picture folders (uses `IFileSystem`) |
| `Pictaurus/ImageLoader.cs` | Lock-free, validated, screen-sized, EXIF-upright decoding |
| `Pictaurus/PictureInfoOverlay.cs` | The half-transparent band: file name, details, description box |
| `Pictaurus/DescriptionEditor.cs` | Click-to-edit description; saves on focus loss via `PhotoDescription` |
| `Pictaurus/PhotoDescription.cs` | Reads/writes a photo's description via the Windows property system (lossless) |
| `Pictaurus/BufferedPanel.cs` | Double-buffered picture surface: every frame is composed off-screen (no flicker) |
| `Pictaurus/ThumbnailStore.cs` | Last 200 pictures shown (newest first, de-duplicated), persisted under `%LocalAppData%\Pictaurus\Thumbnails` |
| `Pictaurus/ThumbnailGrid.cs` | The Tab overlay that shows all thumbnails and reports the one clicked |
| `Pictaurus/RegistrySettingsStore.cs` | Settings in `HKCU\Software\Pictaurus`, plus legacy migration |
| `Pictaurus/Log.cs` | File log at `%LocalAppData%\Pictaurus\log.txt` |
| `Pictaurus.Tests/` | MSTest unit tests, with fakes in `Fakes/` |

## Build, test, and run

```powershell
dotnet build Pictaurus.sln -nologo -v q   # build app + tests
dotnet test Pictaurus.Tests -nologo        # unit tests
Pictaurus\bin\Debug\Pictaurus.exe /d       # debug mode: two small windows on one monitor
Pictaurus\bin\Debug\Pictaurus.exe /c       # settings dialog
```

**Releasing:** bump `Pictaurus/Properties/AssemblyInfo.cs` and add a
`## X.Y.Z - yyyy-MM-dd` section to `CHANGELOG.md` (a test checks that they
match), commit, then push a `vX.Y.Z` tag. `.github/workflows/release.yml`
tests, builds `Installer/` (WiX MSI), and publishes the GitHub Release. Build
the MSI locally with `dotnet build Installer -c Release`.

The app logs to `%LocalAppData%\Pictaurus\log.txt` (via the `Log` class). Read
the new lines after every run: unhandled exceptions are caught and logged there
rather than shown, so a run can "look fine" while the log shows errors.

The `/verify` skill (`.claude/skills/verify`) runs this whole sequence. The
`/debug` command (`.claude/commands/debug.md`) just builds Debug and launches `/d`.

## Working ethic: test, then verify, then commit

These rules are not optional. They exist because a screensaver fails silently
on someone else's machine.

1. **Write the test first when fixing a bug.** Reproduce it in a failing unit
   test, then fix it. If the bug truly cannot be unit tested (pure UI or GDI
   behaviour), say so and describe the manual check you used instead.
2. **Build and run the tests after every change**, not at the end of a batch.
   A change that compiles but has not been tested is unfinished.
3. **Verify the real app.** Passing unit tests is not proof the screensaver
   works. Before calling a change done, launch it with `/d` (and `/c` if
   settings were touched) and confirm the behaviour you changed. If you can't
   observe it yourself, say exactly what the user should check.
4. **Never commit with failing or unrun tests.** If tests can't run, say so
   explicitly. Use `/prep-commit`, and stage specific files only (never
   `git add .`).
5. **Report honestly.** If something was skipped, flaky, or only partly
   verified, say so in the summary.

## Testing approach

- Test project: `Pictaurus.Tests`, an SDK-style project targeting `net481`
  with MSTest, referencing the app project. Run it with `dotnet test`.
  `TestAssemblySetup` redirects `Log` to a temp file for the whole run.
- **Drive the real app without global input.** The owner uses this machine
  while you work. `keybd_event`/`SendInput`/`SetCursorPos` go to whatever
  window is in front, and once typed into the owner's browser. Post
  `WM_KEYDOWN`/`BM_CLICK`/`WM_LBUTTONDOWN` to Pictaurus's own window handles
  (find them with `EnumWindows`/`EnumChildWindows` by process id), and capture
  with `PrintWindow`, not `CopyFromScreen`. Only use real input (for example,
  touch injection) after asking the owner to keep hands off.
- Some behaviour can only be proven in the real exe, not in the test host:
  for example, long paths (the test host uses legacy path handling), DPI,
  touch, and preview parenting. Verify those by driving `Pictaurus.exe` and say
  in the commit how you did it.
- **Push logic out of the forms.** Anything worth testing (argument parsing,
  navigation, shuffle/no-repeat ordering, pause/resume timing, layout maths,
  EXIF orientation mapping, settings round-trip) belongs in plain classes that
  take their dependencies through the constructor.
- **Put interfaces at the seams, and only there**: the file system (picture
  enumeration), the clock (`DateTime.Now` and timers), and randomness. Don't
  add an interface that nothing swaps out.
- **Never write to the owner's photos while testing.** Anything that changes
  a picture file (like the description editor) is tested on generated images
  in a temp folder. For a live test, point the app at a temp folder and back
  up and restore the folder setting, recents and thumbnails.
- Tests must not touch the real picture folders or real user settings. Use
  temp directories and fakes; a registry test uses a throwaway
  `HKCU\Software\Pictaurus.Tests-<guid>` key and deletes it afterwards. Tests that need a real image
  should generate a small one in a temp folder and delete it afterwards.
- Name tests `Method_Scenario_ExpectedResult`.

## C# conventions for this codebase

- One class per file, object-oriented, YAGNI: build only the feature in front
  of us.
- **Dispose every `Image`, `Bitmap`, `Graphics`, `Font`, `Brush`, and `Pen`**
  (`using`, or an explicit `Dispose` when replacing a field). GDI+ handles leak
  fast in a program that runs for hours.
- **Load images defensively.** Corrupt, zero-byte, enormous, or unsupported
  files (HEIC, WebP, RAW) must be skipped and logged, never crash the
  screensaver. Avoid `Image.FromFile`, which locks the file; load from a
  stream or copy into a new `Bitmap`.
- **Draw only in `OnPaint`/`Paint` with `e.Graphics`, and update the screen with
  `Invalidate()`.** Never draw with `Graphics.FromHwnd`/`CreateGraphics`: that
  bypasses double buffering and flashes (a frame-capture probe measured 17
  blank frames in 192 with direct drawing, and 0 with buffered painting).
- **Touch UI controls only on the UI thread.** Background work marshals back
  with `Invoke`/`BeginInvoke`, and shared state needs a lock.
- No empty `catch` blocks. Catch the specific exception, and log it.
- Keep the C# language version compatible with the project (`LangVersion` 7.3).
- Exception filters (`catch (Exception e) when (...)`) are the pattern for "the
  few exception types this operation can throw". A bare `catch (Exception)` is
  only acceptable at a thread boundary, and it must log.

## Windows compatibility checklist

Think about these whenever you touch display, input, or file code:

- Multiple monitors with **different DPI** and **negative coordinates** (a
  monitor left of or above the primary).
- The `/p <hwnd>` preview renders inside the tiny Control Panel window, and
  must not throw or leave a stray process behind.
- Exiting on input: ignore the first tiny mouse-move jitter, but exit on real
  movement, a click, or a keypress (except for the keys the viewer uses).
- Picture folders that are on OneDrive (Files On-Demand placeholders), on
  network shares that may be offline, or have very long paths.
- Both x64 and ARM64 machines. Keep the build AnyCPU unless there's a reason
  not to.
