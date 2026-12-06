using Microsoft.Win32;

namespace Quadrant;

/// <summary>The app itself: a system-tray icon with a menu, global hotkeys and drag-to-snap.</summary>
public sealed class TrayApp : ApplicationContext
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "Quadrant";

    private Settings _settings;
    private readonly WindowManager _windows;
    private readonly HotkeyManager _hotkeys = new();
    private readonly DragSnapper _drag;
    private readonly NotifyIcon _tray;
    private readonly Native.WinEventDelegate _foregroundCallback;
    private readonly IntPtr _foregroundHook;

    // The last real app window the user was in. Clicking the tray icon moves focus to the taskbar,
    // so menu actions apply to this window instead of the current foreground one.
    private IntPtr _lastAppWindow;
    private bool _paused;

    public TrayApp()
    {
        var (settings, error) = Settings.Load();
        _settings = settings;
        _windows = new WindowManager(() => _settings);
        _drag = new DragSnapper(_windows, () => _settings);

        _hotkeys.Pressed += action => _windows.Apply(Native.GetForegroundWindow(), action);

        _foregroundCallback = (_, _, hwnd, idObject, _, _, _) =>
        {
            if (idObject == Native.OBJID_WINDOW && WindowManager.IsSnappable(hwnd)) _lastAppWindow = hwnd;
        };
        _foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, _foregroundCallback, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS);
        _lastAppWindow = Native.GetForegroundWindow();

        _tray = new NotifyIcon
        {
            Icon = AppIcon.Load(),
            Text = "Quadrant",
            Visible = true,
        };
        _tray.MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            // Show the context menu on left-click too, like Magnet's menu bar icon.
            typeof(NotifyIcon).GetMethod("ShowContextMenu",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(_tray, null);
        };

        var problems = _hotkeys.RegisterAll(_settings);
        BuildMenu();

        if (error is not null) Notify(error, ToolTipIcon.Warning);
        else if (problems.Count > 0) ReportHotkeyProblems(problems);
        else if (IsFirstRun()) Notify("Quadrant is running. Press Ctrl+Alt+← / → to snap a window, or drag it to a screen edge.");
    }

    private void BuildMenu()
    {
        var menu = new ContextMenuStrip();

        foreach (var group in SnapActionInfo.MenuGroups)
        {
            foreach (var action in group)
            {
                var item = new ToolStripMenuItem(SnapActionInfo.DisplayName(action));
                if (_settings.Hotkeys.TryGetValue(action.ToString(), out var text) && Hotkey.TryParse(text, out var hk))
                    item.ShortcutKeyDisplayString = hk.ToString();
                var a = action;
                item.Click += (_, _) => _windows.Apply(_lastAppWindow, a);
                menu.Items.Add(item);
            }
            menu.Items.Add(new ToolStripSeparator());
        }

        var drag = new ToolStripMenuItem("Drag to Snap") { Checked = _settings.DragToSnap, CheckOnClick = true };
        drag.CheckedChanged += (_, _) => { _settings.DragToSnap = drag.Checked; SaveSettings(); };
        menu.Items.Add(drag);

        var startup = new ToolStripMenuItem("Start with Windows") { Checked = IsStartupEnabled(), CheckOnClick = true };
        startup.CheckedChanged += (_, _) => SetStartup(startup.Checked);
        menu.Items.Add(startup);

        var pause = new ToolStripMenuItem("Pause Quadrant") { Checked = _paused, CheckOnClick = true };
        pause.CheckedChanged += (_, _) => SetPaused(pause.Checked);
        menu.Items.Add(pause);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Edit Settings…", null, (_, _) => OpenSettingsFile());
        menu.Items.Add("Reload Settings", null, (_, _) => ReloadSettings());
        menu.Items.Add("About Quadrant", null, (_, _) => ShowAbout());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => ExitThread());

        var old = _tray.ContextMenuStrip;
        _tray.ContextMenuStrip = menu;
        old?.Dispose();
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        _drag.Enabled = !paused;
        if (paused) _hotkeys.UnregisterAll();
        else ReportHotkeyProblems(_hotkeys.RegisterAll(_settings));
        _tray.Text = paused ? "Quadrant (paused)" : "Quadrant";
    }

    private void ReloadSettings()
    {
        var (settings, error) = Settings.Load();
        _settings = settings;
        if (!_paused) ReportHotkeyProblems(_hotkeys.RegisterAll(_settings));
        BuildMenu();
        if (error is not null) Notify(error, ToolTipIcon.Warning);
    }

    private void SaveSettings()
    {
        try { _settings.Save(); }
        catch (Exception ex) { Notify($"Couldn't save settings: {ex.Message}", ToolTipIcon.Warning); }
    }

    private static void OpenSettingsFile()
    {
        if (!File.Exists(Settings.FilePath)) new Settings().Save();
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe", $"\"{Settings.FilePath}\"")
        {
            UseShellExecute = true,
        });
    }

    private void ShowAbout()
    {
        var v = typeof(TrayApp).Assembly.GetName().Version?.ToString(3) ?? "";
        MessageBox.Show(
            $"Quadrant {v}\n\nSnap windows with keyboard shortcuts or by dragging them to a screen edge.\n\n" +
            $"Settings file:\n{Settings.FilePath}\n\nAfter editing it, choose \"Reload Settings\" from the tray menu.",
            "About Quadrant", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ReportHotkeyProblems(List<string> problems)
    {
        if (problems.Count == 0) return;
        var shown = string.Join("\n", problems.Take(4)) + (problems.Count > 4 ? $"\n…and {problems.Count - 4} more" : "");
        Notify("Some shortcuts couldn't be set:\n" + shown, ToolTipIcon.Warning);
    }

    private void Notify(string text, ToolTipIcon icon = ToolTipIcon.Info) =>
        _tray.ShowBalloonTip(5000, "Quadrant", text, icon);

    private static bool IsFirstRun()
    {
        var marker = Path.Combine(Settings.Folder, ".welcomed");
        if (File.Exists(marker)) return false;
        try { Directory.CreateDirectory(Settings.Folder); File.WriteAllText(marker, ""); } catch { }
        return true;
    }

    // ---- start with Windows (per-user, no admin needed) ----

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is string;
    }

    private void SetStartup(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) key.SetValue(RunValue, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(RunValue, throwOnMissingValue: false);
        }
        catch (Exception ex)
        {
            Notify($"Couldn't change startup setting: {ex.Message}", ToolTipIcon.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_foregroundHook != IntPtr.Zero) Native.UnhookWinEvent(_foregroundHook);
            _tray.Visible = false;
            _tray.ContextMenuStrip?.Dispose();
            _tray.Dispose();
            _hotkeys.Dispose();
            _drag.Dispose();
        }
        base.Dispose(disposing);
    }
}
