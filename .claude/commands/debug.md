---
description: Build Pictaurus (Debug) and launch it in debug mode (/d)
---

Build the Debug configuration and launch the screensaver in its debug mode, which shows two small windows on one monitor.

1. Stop any Pictaurus already running, so the build can overwrite the exe:
   ```powershell
   Get-Process Pictaurus -ErrorAction SilentlyContinue | Stop-Process -Force
   ```
2. Build:
   ```powershell
   dotnet build Pictaurus.sln -c Debug -nologo -v q
   ```
   If the build fails, show the errors and stop. Don't launch a stale exe.
3. Note how many lines `%LocalAppData%\Pictaurus\log.txt` has, then launch without waiting:
   ```powershell
   Start-Process "Pictaurus\bin\Debug\Pictaurus.exe" -ArgumentList "/d"
   ```
4. After about 5 seconds, confirm the process is still running and show any new
   log lines. Call out any `ERROR` lines.
5. Tell the user it's running. Esc or the X button exits; arrow keys navigate;
   Space/P pause; C copies the picture. Leave it running for them.
