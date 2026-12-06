namespace Quadrant;

/// <summary>Applies snap actions to real windows.</summary>
public sealed class WindowManager
{
    private readonly Func<Settings> _settings;

    // Remembers each window's size before we first snapped it, so "Restore" can put it back.
    private readonly Dictionary<IntPtr, (Rectangle Original, Rectangle Snapped)> _history = new();

    public WindowManager(Func<Settings> settings) => _settings = settings;

    /// <summary>True for normal top-level app windows; false for the desktop, taskbar, tool windows, etc.</summary>
    public static bool IsSnappable(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd) || !Native.IsWindowVisible(hwnd)) return false;
        if ((Native.GetStyle(hwnd) & Native.WS_CHILD) != 0) return false;
        if ((Native.GetExStyle(hwnd) & Native.WS_EX_TOOLWINDOW) != 0) return false;
        if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return false;

        var cls = Native.GetClassName(hwnd);
        return cls is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd"
            or "Windows.UI.Core.CoreWindow" or "XamlExplorerHostIslandWindow" or "NotifyIconOverflowWindow");
    }

    public static IntPtr RootOf(IntPtr hwnd) => hwnd == IntPtr.Zero ? hwnd : Native.GetAncestor(hwnd, Native.GA_ROOT);

    /// <summary>The visible bounds of a window (excludes the invisible resize border Windows 10/11 add).</summary>
    public static Rectangle VisibleBounds(IntPtr hwnd)
    {
        if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT f,
                System.Runtime.InteropServices.Marshal.SizeOf<Native.RECT>()) == 0)
            return f.ToRectangle();
        Native.GetWindowRect(hwnd, out var r);
        return r.ToRectangle();
    }

    public static bool IsResizable(IntPtr hwnd) => (Native.GetStyle(hwnd) & Native.WS_THICKFRAME) != 0;

    /// <param name="screen">Monitor to snap on; defaults to the one the window is mostly on.</param>
    /// <param name="sizeBefore">The window's bounds before the user started dragging it (drag-to-snap),
    /// so Restore returns to that size rather than to where it was dropped.</param>
    public void Apply(IntPtr hwnd, SnapAction action, Screen? screen = null, Rectangle? sizeBefore = null)
    {
        hwnd = RootOf(hwnd);
        if (!IsSnappable(hwnd)) return;
        if (SnapActionInfo.Resizes(action) && !IsResizable(hwnd)) return;

        var current = sizeBefore ?? VisibleBounds(hwnd);
        screen ??= Screen.FromHandle(hwnd);

        switch (action)
        {
            case SnapAction.Restore:
                if (_history.Remove(hwnd, out var h))
                {
                    if (Native.IsZoomed(hwnd)) Native.ShowWindow(hwnd, Native.SW_RESTORE);
                    MoveTo(hwnd, h.Original);
                }
                return;

            case SnapAction.NextDisplay:
            case SnapAction.PreviousDisplay:
                MoveToOtherDisplay(hwnd, screen, action == SnapAction.NextDisplay ? 1 : -1);
                return;

            case SnapAction.Maximize when _settings().Gap <= 0 && (Native.GetStyle(hwnd) & Native.WS_MAXIMIZEBOX) != 0:
                Remember(hwnd, current, screen.WorkingArea);
                Native.ShowWindow(hwnd, Native.SW_MAXIMIZE);
                return;
        }

        var target = Layout.Compute(action, screen.WorkingArea, current, _settings().Gap);
        if (target is null) return;

        // Pressing Left/Right again when the window is already there moves it to the
        // neighbouring monitor's opposite side (left half -> right half of the monitor to the left).
        if (sizeBefore is null && Layout.RoughlyEqual(current, target.Value) &&
            Layout.CrossMonitor(action) is { } cross &&
            NeighbourScreen(screen, cross.Direction) is { } neighbour)
        {
            Apply(hwnd, cross.Mirror, neighbour);
            return;
        }
        Remember(hwnd, current, target.Value);
        MoveTo(hwnd, target.Value);
    }

    private void Remember(IntPtr hwnd, Rectangle current, Rectangle target)
    {
        // If the window is still where we last snapped it, keep the original pre-snap size.
        // Otherwise the user has moved/resized it since, so its current size becomes the new "original".
        var original = _history.TryGetValue(hwnd, out var prev) &&
                       (Native.IsZoomed(hwnd) || Layout.RoughlyEqual(prev.Snapped, current))
            ? prev.Original
            : current;
        _history[hwnd] = (original, target);

        // Avoid unbounded growth from windows that have since closed.
        if (_history.Count > 200)
            foreach (var dead in _history.Keys.Where(k => !Native.IsWindow(k)).ToList())
                _history.Remove(dead);
    }

    /// <summary>The closest monitor directly to the left (-1) or right (+1) that overlaps vertically.</summary>
    private static Screen? NeighbourScreen(Screen from, int direction)
    {
        var b = from.Bounds;
        return Screen.AllScreens
            .Where(s => s.DeviceName != from.DeviceName)
            .Where(s => s.Bounds.Top < b.Bottom && s.Bounds.Bottom > b.Top)
            .Where(s => direction < 0 ? s.Bounds.Right <= b.Left + 1 : s.Bounds.Left >= b.Right - 1)
            .OrderBy(s => direction < 0 ? b.Left - s.Bounds.Right : s.Bounds.Left - b.Right)
            .FirstOrDefault();
    }

    private void MoveToOtherDisplay(IntPtr hwnd, Screen from, int direction)
    {
        var screens = Screen.AllScreens.OrderBy(s => s.Bounds.X).ThenBy(s => s.Bounds.Y).ToList();
        if (screens.Count < 2) return;
        int i = screens.FindIndex(s => s.DeviceName == from.DeviceName);
        var to = screens[((i + direction) % screens.Count + screens.Count) % screens.Count];

        bool wasMaximized = Native.IsZoomed(hwnd);
        if (wasMaximized) Native.ShowWindow(hwnd, Native.SW_RESTORE);
        var current = VisibleBounds(hwnd);
        MoveTo(hwnd, Layout.MapToWorkArea(current, from.WorkingArea, to.WorkingArea));
        if (wasMaximized) Native.ShowWindow(hwnd, Native.SW_MAXIMIZE);
    }

    /// <summary>Moves a window so that its <i>visible</i> frame lands exactly on <paramref name="target"/>.</summary>
    public static void MoveTo(IntPtr hwnd, Rectangle target)
    {
        if (Native.IsZoomed(hwnd) || Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SW_RESTORE);

        // Done twice: when a window crosses to a monitor with a different DPI, Windows rescales it
        // after the first move, so the second call corrects the size.
        for (int pass = 0; pass < 2; pass++)
        {
            Native.GetWindowRect(hwnd, out var outer);
            var visible = VisibleBounds(hwnd);
            int padL = visible.Left - outer.Left, padT = visible.Top - outer.Top;
            int padR = outer.Right - visible.Right, padB = outer.Bottom - visible.Bottom;

            Native.SetWindowPos(hwnd, IntPtr.Zero,
                target.X - padL, target.Y - padT,
                target.Width + padL + padR, target.Height + padT + padB,
                Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER);

            if (Layout.RoughlyEqual(VisibleBounds(hwnd), target, 1)) break;
        }
    }
}
