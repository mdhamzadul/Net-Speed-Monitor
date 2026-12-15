# Chat History & Handoff Log

> **How to resume on another PC:**
> After `git pull`, tell the assistant: *"Read `history/SESSION_LOG.md` and `history/PROJECT_STATE.md` and continue from where we left off."*

---

## Session 1 — 2026-12-15

### 1. GitHub Repository Created
- **User:** Requested a GitHub repo matching the folder name `Net Speed Monitor`.
- **Result:** Created private repository `Net-Speed-Monitor` at https://github.com/mdhamzadul/Net-Speed-Monitor (account `mdhamzadul`).

### 2. Inspected Existing Reference App
- **User:** Asked to check the placed app in the workspace.
- **Result:** Found `netspeedmonitor_2_5_4_0_x64_setup.msi` (`NetSpeedMonitor 2.5.4.0 x64` by Florian Gilles, unsigned, ~3.48 MB).

### 3. Built Custom Net Speed Monitor (v1 -> v2 Taskbar Docked)
- **User:** Wanted a custom functional replacement for NetSpeedMonitor to test first and expand later. Specifically requested that it **dock inside the Windows taskbar** and have a **Settings/Configuration window** similar to NetSpeedMonitor.
- **Result:** Built a standalone C# WinForms app (`.NET Framework 4.x`, compiled with `csc.exe`, zero external dependencies):
  - **Taskbar Docking (`src/Program.cs`):** Automatically detects `Shell_TrayWnd` and `TrayNotifyWnd`, docks directly inside the taskbar (`48px` height, `8px` left of system tray, `L=1535 T=1032 R=1654 B=1080 W=119 H=48` on 1080p), auto-samples taskbar background color, and keeps `HWND_TOPMOST` without stealing focus.
  - **Configuration Dialog (`src/SettingsForm.cs`):** Double-click widget or right-click -> **Configuration...** opens a 3-tab dialog:
    - **General:** Network interface selector, Bitrate/Unit (`KB/s, MB/s` or `Kbps, Mbps`), Update interval (`500`/`1000`/`2000 ms`), Decimal places (`0`/`1`/`2`), Start with Windows (`HKCU\...\Run`).
    - **Layout:** Dock to Taskbar toggle, Taskbar Offset (px), Font Size, Prefix Labels (`▲ / ▼`, `U: / D:`, `UL: / DL:`), Auto-match Taskbar Background, and color pickers (Background, Upload, Download, Text).
    - **Traffic:** Session Downloaded, Uploaded, Total, and Reset Session Counters.
  - **Persistence (`src/Config.cs`):** Saves settings to `%AppData%\NetSpeedMonitor\config.ini`.
  - **Network Sampling (`src/NetworkSampler.cs`):** Tracks per-adapter or all-active-adapter Rx/Tx deltas and session totals.
  - **Build (`build.ps1`):** Compiles `src\*.cs` into `dist\NetSpeedMonitor.exe`.

### 4. Handoff History Setup
- **User:** Requested a `history` folder/file in the workspace saving chat history and answers so work can continue seamlessly on another PC after `git pull`.
- **Result:** Created `history/SESSION_LOG.md` and `history/PROJECT_STATE.md`.

### 5. Black Text & High-Contrast Colors for Light Taskbar
- **User:** Reported that text wasn't visible on the taskbar and asked for black text.
- **Result:** Updated default `TextColor` to black (`#0F0F12`), `UploadColor` to `#0066CC`, and `DownloadColor` to `#107C10` in `src/Config.cs` (and updated existing `%AppData%\NetSpeedMonitor\config.ini`), then rebuilt and relaunched `dist/NetSpeedMonitor.exe`.

### 6. Compact Taskbar Sizing
- **User:** Asked to make the taskbar widget smaller/more compact (since it only shows Mbps/Kbps).
- **Result:** Tightened `MeasureDesiredWidth()` using `TextRenderer.MeasureText("999.9 Kbps", _valueFont)`, centered two compact 16px rows vertically inside the taskbar, and set default `FontSize` to `8.5f`.

### 7. Always Auto-Match Taskbar Background (Hidden from Settings)
- **User:** Asked to keep taskbar background auto-matching always on by default and remove the `Auto-match Taskbar Background` checkbox and `Background` button from Settings.
- **Result:** Removed those controls from `src/SettingsForm.cs` (leaving `Upload`, `Download`, and `Text` color buttons) and locked auto-matching on in `src/Program.cs`.

### 8. Tightened Prefix-to-Value Spacing
- **User:** Asked to reduce the gap after `U:` / `D:` before the speed value.
- **Result:** Added `GetPrefixWidth()` (`16px` for Arrows, `20px` for `U:`/`D:`, `26px` for `UL:`/`DL:`) and updated `MeasureDesiredWidth()` in `src/Program.cs`.

### 9. Bits-Only Default (Hidden Unit Setting)
- **User:** Requested to keep Bits (`Kbps, Mbps`) as the default and hide the `Bitrate / Unit` setting.
- **Result:** Set `SpeedUnit.BitsPerSec` as default in `src/Config.cs`, removed the `Bitrate / Unit` dropdown from `src/SettingsForm.cs` and the context menu in `src/Program.cs`.

### 10. Hidden Update Interval & Decimal Places
- **User:** Requested to keep `Update Interval` (`1000 ms`) and `Decimal Places` (`1`) as defaults and hide them from Settings.
- **Result:** Removed both dropdowns from `src/SettingsForm.cs`, keeping only `Network Interface` and `Start automatically with Windows` on the **General** tab.

### 11. Updated Default Layout Settings
- **User:** Shared their tuned Layout settings and asked to make them the permanent defaults.
- **Result:** Updated `src/Config.cs` defaults to `TaskbarOffsetPx = -8`, `FontSize = 8.0f`, `Labels = LabelStyle.Letters` (`U: / D:`), `DockToTaskbar = true`, `UploadColor = #0066CC`, `DownloadColor = #107C10`, `TextColor = #0F0F12`.

### 12. Fixed Taskbar Background Sampling Coordinate
- **User:** Reported white background when `TaskbarOffsetPx = -8` and asked about update interval.
- **Result:** Changed `SyncWithTaskbar()` in `src/Program.cs` to sample taskbar color at `x - 8` (left of the widget) instead of `rightAnchor - 6` (which overlapped the widget/tray at `-8` offset). Confirmed `UpdateIntervalMs` is still `1000`.

### 13. Changed Default Update Interval to 1250 ms
- **User:** Requested `1500 ms`, then adjusted to `1250 ms`.
- **Result:** Updated `UpdateIntervalMs` to `1250` in `src/Config.cs`, `src/SettingsForm.cs`, and `%AppData%\NetSpeedMonitor\config.ini`.

### 14. Enabled Start with Windows by Default
- **User:** Requested `Start automatically with Windows` to be checked/enabled by default.
- **Result:** Set `AutoStart = true` in `src/Config.cs` and updated `AppConfig.Load()` to register `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\NetSpeedMonitor` on first run.

### 15. Locked Dock to Taskbar as Permanent Default
- **User:** Asked to keep `Dock to Taskbar` always enabled by default so it stays fixed in its taskbar position.
- **Result:** Removed the `Dock to Taskbar` menu item from `src/Program.cs` and the `Dock inside Windows Taskbar` checkbox from `src/SettingsForm.cs`, keeping `DockToTaskbar = true` permanently.

### 16. Moved Hide Toolbar to General Settings & Added About Me
- **User:** Asked to move `Hide Toolbar` into General settings and add an `About Me` section at the bottom of General settings.
- **Result:** Added `HideToolbar` to `src/Config.cs`, added the `Hide Toolbar` checkbox and `About Me` group box to `src/SettingsForm.cs`, and removed `Hide Toolbar` from the right-click menu in `src/Program.cs`.

### 17. Removed Hide Toolbar Completely
- **User:** Decided `Hide Toolbar` is not needed and asked to remove it.
- **Result:** Removed `HideToolbar` from `src/Config.cs`, `src/SettingsForm.cs`, and `src/Program.cs`.

### 18. Updated About Me with Hamza & Icon Links
- **User:** Asked for `About Me` to show only `Hamza` and two clean icon-based links (LinkedIn + GitHub repo) without displaying long URLs.
- **Result:** Updated `About Me` in `src/SettingsForm.cs` to display `Hamza` plus clickable `LinkedIn` (`in` badge) and `GitHub Repo` (`GH` badge) buttons with tooltips.

### 19. Removed Network Interface from Right-Click Menu
- **User:** Asked to remove `Network Interface` from the right-click menu since it's already in General settings.
- **Result:** Removed `ifaceMenu` from `RebuildMenu()` in `src/Program.cs`.

### 20. Added Persistent Hourly / Daily / Monthly Traffic Tracking
- **User:** Asked to add a compact `Hourly / Daily / Monthly` dropdown on the far right of the **Traffic** tab and display the recorded usage history.
- **Result:** Created `src/TrafficStore.cs` (`%AppData%\NetSpeedMonitor\traffic.dat`), wired it into `NetworkSampler` & `SpeedBarForm`, and updated the **Traffic** tab in `src/SettingsForm.cs` with a `Session / Hourly / Daily / Monthly` dropdown, current summary, and history table.

### 21. Added Dropdown Submenu to Traffic Menu Item
- **User:** Requested a dropdown arrow on the right corner of the `Traffic: ▼ ... ▲ ...` item in the right-click menu.
- **Result:** Enabled `trafficMenu` in `src/Program.cs` with a submenu showing `Session`, `Hourly`, `Daily`, `Monthly` totals and `Open Traffic History...` (opens Configuration directly to the Traffic tab).

### 22. Added Traffic History Backup (Download) & Sync (Upload)
- **User:** Asked for `Download Backup` and `Upload & Sync` buttons in the **Traffic** tab to back up history and sync it on another PC, defaulting to the `Downloads` folder with `.csv` format.
- **Result:** Added `ExportTo()` (CSV) and idempotent `ImportAndSync()` (supports `.csv` and `.dat`, `Math.Max` per period) in `src/TrafficStore.cs`, and added `Download Backup` + `Upload & Sync` buttons defaulting to `%UserProfile%\Downloads` in `src/SettingsForm.cs`.
