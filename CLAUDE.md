# Quadrant — notes for Claude Code

Quadrant is a Windows system-tray app (C#, .NET 10, WinForms) that snaps windows into halves, quarters and thirds. You can do it with global hotkeys or by dragging a window to a screen edge. It is modelled on Magnet for macOS. The owner wants to use it personally first and possibly publish it later (Microsoft Store or winget).

## Build and run
- `dotnet build` builds the solution. `dotnet run --project src/Quadrant` runs it, and a tray icon appears.
- `.\publish.ps1` makes self-contained single-file exes in `publish\win-x64` and `publish\win-arm64`.
- Only one instance can run at a time (named mutex). Quit the tray app before running a new build.
- Runtime errors are logged to `error.log` and settings live in `settings.json`, both in `%APPDATA%\Quadrant` (or the package LocalState folder for Store installs).

## Architecture
- `Layout.cs` holds pure geometry with no Win32 calls. Put new snap layouts and drag zones here, and keep them testable.
- `WindowManager.cs` holds every call that moves a window. It aligns the *visible* frame using `DWMWA_EXTENDED_FRAME_BOUNDS`, so Win10/11 invisible borders don't leave gaps. It applies `SetWindowPos` twice to survive DPI changes between monitors, and keeps a per-window history for Restore.
- `DragSnapper.cs` uses a WinEvent hook on `EVENT_SYSTEM_MOVESIZESTART/END`. A `WM_NCHITTEST` check skips border-resizes. A 15 ms timer polls the cursor during a drag. It snaps on release with two delayed applies, to win any race with Windows' own Snap.
- `TrayApp.cs` is the `ApplicationContext`. It tracks the last real foreground window so tray-menu actions target it (clicking the tray moves focus to the taskbar).
- The app is per-monitor DPI aware (V2), set in the csproj, so all coordinates are physical pixels.
- All P/Invoke lives in `Native.cs`, except package detection in `Packaging.cs`.
- `Packaging.cs` detects a Microsoft Store (MSIX) install. Packaged builds keep settings in the package LocalState folder and use the manifest StartupTask (`QuadrantStartup`); plain .exe builds use %APPDATA% and the HKCU Run key.
- Store packaging lives in `packaging/` (manifest template, assets, `build-msix.ps1`, `store-identity.json`); CI builds the `.msixbundle`. See `STORE.md`.
- Privacy promise (see `PRIVACY.md`): no network access, telemetry, analytics or AI. Don't add any without the owner explicitly asking.

## Conventions
- Adding a snap action means: add it to the `SnapAction` enum, add a `DisplayName`, add it to `MenuGroups`, add a case in `Layout.Compute`, and add a default in `Settings.DefaultHotkeys`. Every action must have a default hotkey entry, even if it is `""`.
- Don't block the UI thread. WinEvent and hotkey callbacks run on it.
- Keep it dependency-free (no NuGet packages) unless there's a strong reason.

## Status / ideas not yet built
- Unit tests: `Layout` and `Hotkey.TryParse` are pure and easy to cover with an xUnit project in `tests/`.
- A settings window (currently users edit JSON in Notepad).
- Restoring a window's original size as soon as it is dragged out of a snapped position (Magnet does this).
- Custom user-defined layouts and zones.
- Store product ID: 9P9DJHMS2K0X (https://apps.microsoft.com/detail/9P9DJHMS2K0X). Identity values are in `packaging/store-identity.json`.
- A winget manifest; code signing for the plain exe (unsigned exes trigger SmartScreen warnings).
- Store name is "Quadrant Window Manager" (reserved; must match the manifest DisplayName). Publisher display name: Tambark Creek Solutions. The tray and short UI text keep "Quadrant".
