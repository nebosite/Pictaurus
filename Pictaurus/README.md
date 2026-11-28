Building and deploying:

* Requires .NET Framework 4.8.1, which ships with Windows 11 22H2 and later
  (on older Windows 10 machines, install it from Microsoft).
* App only: `dotnet build Pictaurus.sln -c Release` writes `Pictaurus\bin\Release\Pictaurus.scr`
  (and `Pictaurus.scr.config`). To try it by hand, right-click the `.scr` and choose **Install**.
* Installer: `dotnet build Installer -c Release` writes `Installer\bin\x64\Release\Pictaurus.msi`.
  It installs `Pictaurus.scr` and its `.config` into `C:\Windows\System32` (admin), adds a
  Start-menu shortcut "Use Pictaurus as my screen saver", and upgrades older versions in place.
* Launching by hand: Windows runs `.scr` files (and shortcuts to them) as `"%1" /S`, ignoring any
  arguments. To pass `/d` or `/c`, start the process directly (for example
  `Start-Process` with `-UseShellExecute:$false`, or run `Pictaurus.exe` from the build output). WiX comes from NuGet; nothing to install.
* Releasing: bump `Properties/AssemblyInfo.cs` and add the version to `CHANGELOG.md` (a unit test
  checks that they match). Commit, then `git tag vX.Y.Z` and `git push origin vX.Y.Z`. The
  `Release` GitHub Actions workflow tests, builds the MSI, and publishes a GitHub Release.

Settings live in `HKCU\Software\Pictaurus`. Settings from older versions
(`HKCU\Software\Mightybits\Pictaurus\<version>`) are copied over on first run.
Errors are logged to `%LocalAppData%\Pictaurus\log.txt`. Thumbnails of recently seen pictures
are kept in `%LocalAppData%\Pictaurus\Thumbnails`.
