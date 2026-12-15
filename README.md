# Net Speed Monitor

A lightweight, native Windows 11/10 network speed monitor that docks directly inside your Windows Taskbar—inspired by the classic NetSpeedMonitor.

## Features
- **Taskbar-Docked Live Speed Bar:** Sits cleanly inside the Windows Taskbar next to the system tray, auto-matching your taskbar's light or dark background.
- **Persistent Traffic History:** Tracks **Session**, **Hourly**, **Daily**, and **Monthly** download/upload usage (`%AppData%\NetSpeedMonitor\traffic.dat`).
- **Quick Tray & Menu Submenu:** Right-click the widget or system tray icon to view `Session / Hourly / Daily / Monthly` totals or jump straight to **Traffic History**.
- **CSV Backup & Sync:** Export your traffic history to `%UserProfile%\Downloads\NetSpeedMonitor_Traffic_yyyy-MM-dd.csv` and import/sync it on another PC without double-counting.
- **Configuration Window:** Double-click the widget (or right-click -> **Configuration...**) to customize network adapter, font size, prefix labels, colors, and taskbar offset.

## Default Settings
| Setting | Default Value |
| :--- | :--- |
| **Network Interface** | All Active Interfaces |
| **Speed Unit** | Bits (`bps`, `Kbps`, `Mbps`, `Gbps`) |
| **Update Interval** | `1250 ms` |
| **Decimal Places** | `1` |
| **Start with Windows** | Enabled (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) |
| **Dock to Taskbar** | Enabled (`-8 px` horizontal offset) |
| **Taskbar Background** | Auto-matched to taskbar color |
| **Prefix Labels** | `U: / D:` |
| **Font Size** | `8.0 pt` (`Segoe UI`) |
| **Colors** | Upload `#0066CC`, Download `#107C10`, Text `#0F0F12` |

## Download & Run
1. Download `NetSpeedMonitor.exe` (single standalone executable, no installer or external runtime required).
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
