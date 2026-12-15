# Project State — Net Speed Monitor

## Repository & Workspace
- **GitHub Repo:** https://github.com/mdhamzadul/Net-Speed-Monitor (Private)
- **Local Workspace:** `o:\AI\Net Speed Monitor`
- **Tech Stack:** C# WinForms targeting Windows built-in .NET Framework 4.x (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`), no external SDKs required.

## File Map
- `src/Program.cs` — `SpeedBarForm` (taskbar-docked widget, tray icon, context menu with Traffic submenu, taskbar color sampling) and `Program.Main`
- `src/SettingsForm.cs` — Tabbed Configuration window (`General` with About Me, `Layout`, `Traffic` with period dropdown & CSV backup/sync)
- `src/NetworkSampler.cs` — `NetworkSampler` and `SpeedFormatter`
- `src/TrafficStore.cs` — Persistent Hourly/Daily/Monthly traffic store (`traffic.dat`) + CSV export/sync
- `src/Config.cs` — `AppConfig` INI persistence (`%AppData%\NetSpeedMonitor\config.ini`) and Windows autostart registry helper
- `build.ps1` — Builds single-file `dist/NetSpeedMonitor.exe`
- `.gitignore` — Excludes `dist/`, `*.exe`, `*.msi`
- `README.md` — Full documentation, default settings table, build & download instructions
- `history/SESSION_LOG.md` — Chronological chat & decision log

## Build & Run
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\NetSpeedMonitor.exe
```

## Current Status & Next Ideas
- **Status:** v1.0.0 release-ready standalone `NetSpeedMonitor.exe` built, verified, and pushed to GitHub.
