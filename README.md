# Quadrant Window Manager

**A free, Magnet-style window manager for Windows.** If you use [Magnet](https://magnet.crowdcafe.com) on your Mac and miss it on your PC, Quadrant gives you the same way of working: snap any window into halves, quarters, thirds or two-thirds of the screen with a keyboard shortcut, or by dragging it to a screen edge or corner. It lives quietly in the system tray, never connects to the internet, and has no tracking and no AI.

**[Get it from the Microsoft Store](https://apps.microsoft.com/detail/9P9DJHMS2K0X)** (free, beta). Or download a standalone `Quadrant.exe` from the [latest build](../../actions/workflows/build.yml) under **Artifacts**.

## Build and run from source

You need the **.NET 10 SDK** (or newer). Check what you have with `dotnet --list-sdks`. If nothing is installed:

```powershell
winget install Microsoft.DotNet.SDK.10
```

Then, from this folder (in PowerShell or the VS Code terminal):

```powershell
dotnet run --project src/Quadrant
```

A blue 2×2 grid icon appears in the system tray. If you don't see it, click the **^** arrow next to the clock. Click the icon to open the menu.

## Shortcuts

| Action | Shortcut |
|---|---|
| Left / Right half (press again to move to the next monitor) | Ctrl+Alt+← / → |
| Top / Bottom half | Ctrl+Alt+↑ / ↓ |
| Top-left / Top-right quarter | Ctrl+Alt+U / I |
| Bottom-left / Bottom-right quarter | Ctrl+Alt+J / K |
| Left / Center / Right third | Ctrl+Alt+D / F / G |
| Left / Right two-thirds | Ctrl+Alt+E / T |
| Center two-thirds | Ctrl+Alt+R |
| Maximize | Ctrl+Alt+Enter |
| Almost maximize (90%) | Ctrl+Alt+M |
| Center (keep size) | Ctrl+Alt+C |
| Restore previous size | Ctrl+Alt+Backspace |
| Next / Previous display | Ctrl+Alt+Shift+→ / ← |

**Drag to snap:**

| Drag to | Result |
|---|---|
| Left or right edge | Half |
| Corners | Quarter |
| Top edge | Maximize |
| Bottom edge | Thirds (left, center or right, depending on where along the edge you drop it) |

A blue preview shows where the window will land. Press Esc during a drag to cancel.

## Settings

Choose **Edit Settings…** in the tray menu. Settings are stored in `%APPDATA%\Quadrant\settings.json`. After you save the file, choose **Reload Settings**.

```jsonc
{
  "DragToSnap": true,
  "ShowPreview": true,
  "EdgeThreshold": 6,      // px from the edge that triggers drag-snapping
  "CornerSize": 80,        // px from a corner that counts as "corner"
  "Gap": 0,                // px gap around snapped windows (try 8)
  "PreviewColor": "#3B82F6",
  "Hotkeys": { "LeftHalf": "Ctrl+Alt+Left", ... }   // "" disables one
}
```

Modifiers you can use in shortcuts: `Ctrl`, `Alt`, `Shift`, `Win`. Keys can be letters, digits, `Left`/`Right`/`Up`/`Down`, `Enter`, `Backspace`, `F1`–`F12`, `Home`, `End`, and so on.

## Known quirks

- **A shortcut doesn't work.** Another app may have claimed it, and Quadrant shows a notification when that happens. Some Intel graphics drivers use Ctrl+Alt+arrow keys to rotate the screen; turn that off in Intel Graphics Command Center, or change Quadrant's shortcuts.
- **European keyboards.** On these layouts Ctrl+Alt is the same as AltGr, so Ctrl+Alt+E may type € instead of snapping. If that bothers you, switch those shortcuts to `Ctrl+Win+...`.
- **Admin windows.** Windows running as Administrator (Task Manager, for example) can't be moved by a normal app. This is a Windows security rule. You can run Quadrant as admin if you need it.
- **Windows' built-in Snap.** It also reacts to edge drags. The two usually agree, because both make halves and quarters. If they fight, turn off Settings → System → Multitasking → **Snap windows**.

## Download a ready-made .exe (no Store)

Every push to `main` is built on a Windows machine by GitHub Actions. To download the result:

1. Open the **Actions** tab and click the latest **Build** run.
2. Download **Quadrant** from its **Artifacts** section.

Pushing a version tag (for example `git tag v0.1.0 && git push --tags`) also publishes a GitHub Release with the exe files attached.

## Build a standalone .exe

```powershell
.\publish.ps1
```

This creates `publish\win-x64\Quadrant.exe` (plus an ARM64 version) that runs on any Windows 10 or 11 PC without .NET installed. Copy it anywhere, run it, and turn on **Start with Windows** from the tray menu.

## Credits

Quadrant is inspired by [Magnet](https://magnet.crowdcafe.com), the excellent window manager for macOS, and borrows its keyboard-shortcut layout. Quadrant is an independent project and is not affiliated with or endorsed by Magnet or its developers.

## Privacy

Quadrant never connects to the internet: no telemetry, analytics, ads or AI. See [PRIVACY.md](PRIVACY.md).

## Microsoft Store

See [STORE.md](STORE.md). Each GitHub build also produces a Store-ready `.msixbundle`.

## Project layout

```
src/Quadrant/
  Program.cs         entry point, single-instance check, error log
  TrayApp.cs         tray icon, menu, start-with-Windows, wiring
  WindowManager.cs   moves/resizes real windows (handles invisible borders, DPI, restore history)
  Layout.cs          pure geometry: action → rectangle, cursor → drag zone
  DragSnapper.cs     detects window drags, shows preview, snaps on release
  PreviewOverlay.cs  the translucent click-through preview
  Hotkey.cs          parses "Ctrl+Alt+Left", registers global hotkeys
  Settings.cs        JSON settings with defaults
  Native.cs          all Win32 interop in one place
```
