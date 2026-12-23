# PinkMode — Windows 11 Desktop Appearance Manager

**PinkMode** is a polished, 100% local and offline Windows 11 desktop application that lets you switch between two completely different desktop appearances with one click — **without deleting, overwriting, or rebuilding any of your customization files**:

- **Pink Mode:** Restores your customized luxury dark burgundy & pink desktop, wallpaper, Rainmeter widgets, hidden desktop shortcuts, and supported Windows appearance settings.
- **Work Mode:** Switches cleanly to a calm, discreet, presentation-ready desktop suitable for college, work, presentations, and screen sharing.

---

## Key Features

- **Luxury dark burgundy & glossy pink WPF interface** with rounded cards, subtle shadows, custom vector bow/heart/diamond icons, live accent-color presets, and zero external runtime dependencies.
- **Bundled default Pink Mode wallpaper & 16 coordinated `.ico` icons** embedded directly inside `PinkMode.exe` (extracted safely into `%USERPROFILE%\PinkMode\` on first run without overwriting your files). Switching back to **Normal / Work Mode** automatically restores your original Windows `This PC`, `Recycle Bin`, and matched `.lnk` shortcut icons.
- **One-click switching engine** with step-by-step live verification, pre-switch rollback backups, and automatic rollback if a critical step fails halfway through.
- **Non-destructive Rainmeter integration:**
  - Auto-detects `Rainmeter.exe`, `Rainmeter.ini`, and your `Skins` folder (or lets you select them manually).
  - Reads `Rainmeter.ini` **read-only** (handles UTF-16 LE BOM cleanly).
  - **Never** modifies `.ini` skin files, widget positions, or HWiNFO64 sensor configurations.
  - Three selectable strategies:
    1. **HideShow** *(recommended default)* — uses `!Hide` / `!Show` bangs, preserving exact positions, `Active=1`, and HWiNFO polling.
    2. **UnloadLoad** — uses `!DeactivateConfig` / `!ActivateConfig` to unload widgets during Work Mode and reload them in Pink Mode.
    3. **StopStart** — sends `!Quit` cleanly in Work Mode (flushing widget positions) and relaunches `Rainmeter.exe` in Pink Mode.
- **Backup & SHA-256 verified recovery system** stored in `%USERPROFILE%\PinkMode\`:
  ```text
  %USERPROFILE%\PinkMode\
  ├── Backups\
  │   ├── Original\     (untouchable baseline saved before first switch)
  │   ├── PinkMode\     (separate Pink Mode backups)
  │   ├── WorkMode\     (separate Work Mode backups)
  │   ├── Snapshots\    (user-created named restore snapshots)
  │   └── Auto\         (automatic pre-switch rollback snapshots)
  ├── Wallpapers\       (optional generated neutral 1920x1080 Work Mode wallpaper)
  ├── Icons\
  ├── Rainmeter\
  ├── Config\           (config.json, state.json)
  ├── Logs\             (daily logs: pinkmode-YYYY-MM-DD.log)
  └── Recovery\         (pending-transaction.json for interrupted-switch detection)
  ```
- **Reversible desktop shortcut hiding:**
  - Optional global hide using the documented `SHGetSetSettings` (`SSF_HIDEICONS`) shell API.
  - Optional per-shortcut hiding toggles only the reversible `Hidden` file attribute on selected `.lnk` / `.url` shortcut files — **never** moves, renames, or deletes personal folders or documents.
- **Optional startup convenience:**
  - Opt-in **Launch PinkMode when Windows starts** (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\PinkMode`, no admin required).
  - Does **not** auto-switch modes on startup unless you explicitly choose a startup restore option.
- **100% local & offline:** No telemetry, no internet access, no admin privileges required.

---

## Running the Standalone Executable

1. Copy **`dist\PinkMode.exe`** to any folder you prefer (for example, `C:\Users\<YourName>\Apps\PinkMode\`).
2. Double-click **`PinkMode.exe`** to launch.
   - Built as a native **Windows x64 WPF** executable targeting **.NET Framework 4.7.2**, which is pre-installed on every Windows 11 system — no separate runtime download or installer is required.
3. Open **Settings & Detection**:
   - Select your existing **Pink Mode wallpaper**.
   - Select a **Work Mode wallpaper** (or click **Generate Clean Neutral 1920×1080 Wallpaper**).
   - Click **Auto-Detect Rainmeter** (or browse to `Rainmeter.exe`, `Rainmeter.ini`, and your `Skins` folder).
   - Choose your preferred Rainmeter switching strategy (`HideShow` recommended).
   - Optionally check specific desktop shortcuts to hide in Work Mode.
   - Click **Save Settings**.
4. Return to **Dashboard** and click **ACTIVATE WORK MODE** or **ACTIVATE PINK MODE**.
   - Before your first switch, PinkMode automatically saves an untouchable **Original** baseline backup.

---

## Recovery Actions

Open **Backups & Recovery** for:
- **Restore Previous Appearance** — rolls back using the latest automatic pre-switch snapshot.
- **Restore Pink Mode** — restores from the latest valid Pink Mode backup.
- **Restore Work Mode** — restores from the latest valid Work Mode backup.
- **Restore Original Windows Appearance** — restores the baseline captured before PinkMode made any changes.
- **Create Named Restore Snapshot** — saves an on-demand SHA-256 verified snapshot.
- **Verify Integrity** — validates every file and SHA-256 checksum before restoring.
- **Open Backup Folder** — opens `%USERPROFILE%\PinkMode\Backups\` in File Explorer.

If PinkMode ever shuts down mid-switch, it automatically detects `Recovery\pending-transaction.json` on the next launch and displays a **Roll Back Now** banner on the Dashboard.

---

## Windows 11 Compatibility & Limitations

PinkMode intentionally avoids unreliable registry hacks, system-file patches, and undocumented hooks.

| Feature | Status | Notes |
| --- | --- | --- |
| Desktop Wallpaper (Static Image) | Fully Supported | Uses Win32 `SystemParametersInfo` + read-back verification. |
| Rainmeter Widgets & Skins | Fully Supported | Official CLI bangs (`!Hide`/`!Show`, `!DeactivateConfig`/`!ActivateConfig`, `!Quit`). Never edits `.ini` or HWiNFO files. |
| Light / Dark Mode & Transparency | Fully Supported | Standard `HKCU\...\Personalize` keys + `ImmersiveColorSet` broadcast + read-back verification. |
| Desktop Icons & Selected Shortcuts | Fully Supported | `SHGetSetSettings` or reversible `Hidden` flag on `.lnk`/`.url` files only. |
| Taskbar Color & Transparency | Partially Supported | Can toggle `ColorPrevalence` tint; Windows 11 ignores it in Light Mode and does not expose glossy pink gradients natively. |
| This PC & Recycle Bin Icons | Partially Supported | Opt-in `HKCU\...\Explorer\CLSID` overrides with backup/restore; Explorer may cache briefly until F5 refresh. |
| Mouse Cursor Scheme | Partially Supported | Opt-in `HKCU\Control Panel\Cursors` + `SPI_SETCURSORS`; some UWP apps cache until sign-out. |
| Wallpaper Engine | Partially Supported | Detected automatically; optional `-control pause` / `-control play` CLI integration. |
| Individual Folder Icons (`desktop.ini`) | Manual / Backup Only | Folder icon directories can be backed up safely; arbitrary personal folders are never altered. |
| Custom File Explorer Pink Themes | Manual / Unsupported | No public Windows 11 API exists for custom Explorer theme styling. |
| Lock Screen Image | Manual / Unsupported | Protected by WinRT/system policy; change via Windows Settings > Personalization > Lock screen. |
| Chrome New-Tab Background & Theme | Manual / Preserved | Chrome locks profile preferences externally. Recommended tip: create a second Chrome profile for Work/College. |

---

## Safe Uninstall Procedure

PinkMode never installs background services or modifies system files:

1. Switch back to **Pink Mode** (or click **Restore Original Windows Appearance** in **Backups & Recovery**).
2. In **Settings & Detection**, uncheck **Launch PinkMode when Windows starts** (if enabled) and click **Save Settings**.
3. Close PinkMode and delete **`PinkMode.exe`**.
4. Your wallpapers, custom icons, Rainmeter skins, HWiNFO configs, Chrome theme, and `%USERPROFILE%\PinkMode\` backups remain completely untouched.

---

## Building from Source

Requirements: Visual Studio 2022/2026 Build Tools or MSBuild 15+ with .NET Framework 4.7.2 targeting pack (no NuGet packages required).

```powershell
# Optional: regenerate multi-resolution app icon
powershell -ExecutionPolicy Bypass -File .\GenerateIcon.ps1

# Build app and automated test suite
MSBuild.exe PinkMode.sln /p:Configuration=Release /p:Platform=x64 /v:minimal

# Run automated tests (uses an isolated temp directory)
.\tests\PinkMode.Tests\bin\Release\PinkMode.Tests.exe
```

## Project Architecture

```text
Pinkify/
├── PinkMode.sln
├── GenerateIcon.ps1
├── dist/
│   └── PinkMode.exe                # Standalone Windows executable
├── src/PinkMode/
│   ├── Assets/pinkmode.ico         # Multi-resolution custom icon (16..256 px)
│   ├── Helpers/                    # JSON serializer, SHA-256, validators, wallpaper generator, converters
│   ├── Models/                     # AppConfig, AppState, BackupManifest, SwitchResult, enums
│   ├── Services/                   # SwitchingEngine, BackupService, RainmeterService, SystemAppearanceService,
│   │                               #   WallpaperEngineService, StartupService, ConfigService, LoggerService
│   ├── Themes/PinkModeTheme.xaml   # Dark cherry/burgundy & glossy pink luxury theme dictionary
│   ├── ViewModels/MainViewModel.cs # Reactive MVVM coordinator
│   └── Views/                      # Dashboard, Settings, Recovery, Limitations, Activity Log
└── tests/PinkMode.Tests/           # 15 automated test cases covering all switching & safety scenarios
```
