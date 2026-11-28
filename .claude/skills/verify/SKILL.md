---
name: verify
description: Build Pictaurus, run its unit tests, and launch the screensaver in debug mode to confirm a change really works. Use before declaring work done and before every commit.
---

# Verify a Pictaurus change

Run these steps in order and stop at the first failure. Report what you
observed at each step, including anything you could not check.

1. **Build**
   ```powershell
   dotnet build Pictaurus.sln -nologo -v q
   ```
   Fix new warnings in files you touched.

2. **Unit tests**
   ```powershell
   dotnet test Pictaurus.Tests -nologo
   ```
   If `Pictaurus.Tests` does not exist yet, say so plainly. Don't claim the
   change is tested.

3. **Run the real app**
   - Launch `Pictaurus\bin\Debug\Pictaurus.exe /d` in the background. Check that
     the process stays alive for about 15 seconds (it hasn't crashed), then
     stop it.
   - Read the lines the run added to `%LocalAppData%\Pictaurus\log.txt`. Any
     `ERROR` line is a failure to investigate, even if the window looked fine.
   - If settings code changed, also launch with `/c`.
   - To press keys or click buttons, post messages to Pictaurus's own windows
     (see CLAUDE.md, "Drive the real app without global input"). Never send
     global keyboard or mouse input.
   - Behaviour you can't observe (visual output, key handling, multi-monitor):
     list exact manual steps for the user to check.

4. **Clean up**: stop any Pictaurus processes you started and delete any temp
   folders or images created for testing.

5. **Summarize**: build ✓/✗, tests (passed/failed/total), app run ✓/✗, and
   the manual checks still outstanding.
