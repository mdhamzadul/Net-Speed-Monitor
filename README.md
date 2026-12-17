# Net Speed Monitor

A lightweight, native Windows 11/10 network speed monitor that docks directly inside your Windows Taskbar—inspired by the classic NetSpeedMonitor.

## 1-Click Download
- **[Download Installer — NetSpeedMonitor_Setup.exe (Recommended)](https://github.com/mdhamzadul/Net-Speed-Monitor/releases/latest/download/NetSpeedMonitor_Setup.exe)** — Classic Windows Setup Wizard (`Next -> Install -> Finish`) with Start Menu shortcut, auto-start, and Windows Uninstall support.
- **[Download Portable — NetSpeedMonitor.exe](https://github.com/mdhamzadul/Net-Speed-Monitor/releases/latest/download/NetSpeedMonitor.exe)** — Single standalone executable (~40 KB), no installer required.

## Features
- **Taskbar-Docked Live Speed Bar:** Sits cleanly inside the Windows Taskbar next to the system tray, auto-matching your taskbar's light or dark background.
- **Auto-Update (Every 7 Days):** Automatically checks GitHub Releases every 7 days and updates seamlessly when a new version is available, plus a manual **Check for Updates** option in **General** settings.
- **Persistent Traffic History:** Tracks **Session**, **Hourly**, **Daily**, and **Monthly** download/upload usage (`%AppData%\NetSpeedMonitor\traffic.dat`).
- **Quick Tray & Menu Submenu:** Right-click the widget or system tray icon to view `Session / Hourly / Daily / Monthly` totals or jump straight to **Traffic History**.
- **CSV Backup & Sync:** Export your traffic history to `%UserProfile%\Downloads\NetSpeedMonitor_Traffic_yyyy-MM-dd.csv` and import/sync it on another PC without double-counting.
- **Configuration Window:** Double-click the widget (or right-click -> **Configuration...**) to customize network adapter, font size, prefix labels, colors, taskbar offset, and updates.

## Default Settings
| Setting | Default Value |
| :--- | :--- |
| **Network Interface** | All Active Interfaces |
| **Speed Unit** | Bits (`bps`, `Kbps`, `Mbps`, `Gbps`) |
| **Update Interval** | `1250 ms` |
| **Decimal Places** | `1` |
| **Start with Windows** | Enabled (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) |
| **Auto-Update** | Enabled (checks GitHub Releases every 7 days) |
| **Dock to Taskbar** | Enabled (`-8 px` horizontal offset) |
| **Taskbar Background** | Auto-matched to taskbar color |
| **Prefix Labels** | `U: / D:` |
| **Font Size** | `8.0 pt` (`Segoe UI`) |
| **Colors** | Upload `#0066CC`, Download `#107C10`, Text `#0F0F12` |

## Run
1. Download `NetSpeedMonitor.exe` using the **1-Click Download** link above.
2. Double-click `NetSpeedMonitor.exe` to start—it will appear on your taskbar and automatically enable **Start with Windows**.

## Build from Source
Requires only Windows built-in .NET Framework 4.x (`csc.exe`):
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
.\dist\NetSpeedMonitor.exe
```

## Local Data Files
- **Settings:** `%AppData%\NetSpeedMonitor\config.ini`
- **Traffic History:** `%AppData%\NetSpeedMonitor\traffic.dat`
