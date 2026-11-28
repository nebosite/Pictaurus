To deploy:

* Requires .NET Framework 4.8.1, which ships with Windows 11 22H2 and later
  (on older Windows 10 machines, install it from Microsoft).
* Build the release: `dotnet build Pictaurus.sln -c Release`
* The build writes `Pictaurus\bin\Release\Pictaurus.scr` (and `Pictaurus.scr.config`)
  next to `Pictaurus.exe`.
* Install: right-click `Pictaurus.scr` and choose **Install**, or copy both
  `Pictaurus.scr` and `Pictaurus.scr.config` to `C:\Windows\System32` (needs admin).
  The build is AnyCPU, so it runs natively on x64 and ARM64; no SysWOW64 copy is needed.

Settings live in `HKCU\Software\Pictaurus`. Settings from older versions
(`HKCU\Software\Mightybits\Pictaurus\<version>`) are copied over on first run.
Errors are logged to `%LocalAppData%\Pictaurus\log.txt`.
