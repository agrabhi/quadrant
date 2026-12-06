namespace Quadrant;

/// <summary>
/// Drag-to-snap: watches for the user dragging any window (via a WinEvent hook), shows a preview
/// when the cursor reaches a screen edge or corner, and snaps the window there on release.
/// </summary>
public sealed class DragSnapper : IDisposable
{
    private readonly WindowManager _windows;
    private readonly Func<Settings> _settings;
    private readonly Native.WinEventDelegate _callback; // kept in a field so the GC doesn't collect it
    private readonly IntPtr _hook;
    private readonly System.Windows.Forms.Timer _poll = new() { Interval = 15 };
    private readonly PreviewOverlay _overlay = new();

    private IntPtr _dragging;
    private Rectangle _startBounds;
    private SnapAction? _zone;
    private Screen? _zoneScreen;

    public bool Enabled { get; set; } = true;

    public DragSnapper(WindowManager windows, Func<Settings> settings)
    {
        _windows = windows;
        _settings = settings;
        _callback = OnWinEvent;
        _hook = Native.SetWinEventHook(Native.EVENT_SYSTEM_MOVESIZESTART, Native.EVENT_SYSTEM_MOVESIZEEND,
            IntPtr.Zero, _callback, 0, 0, Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS);
        _poll.Tick += (_, _) => Track();
    }

    private void OnWinEvent(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (idObject != Native.OBJID_WINDOW) return;
        if (evt == Native.EVENT_SYSTEM_MOVESIZESTART) OnDragStart(hwnd);
        else if (evt == Native.EVENT_SYSTEM_MOVESIZEEND) OnDragEnd(hwnd);
    }

    private void OnDragStart(IntPtr hwnd)
    {
        if (!Enabled || !_settings().DragToSnap) return;
        hwnd = WindowManager.RootOf(hwnd);
        if (!WindowManager.IsSnappable(hwnd) || !WindowManager.IsResizable(hwnd)) return;
        if (IsResizeDrag(hwnd)) return; // user is resizing by a border, not moving

        _dragging = hwnd;
        _startBounds = WindowManager.VisibleBounds(hwnd);
        _zone = null;
        _poll.Start();
    }

    private void OnDragEnd(IntPtr hwnd)
    {
        if (_dragging == IntPtr.Zero) return;
        _poll.Stop();
        _overlay.Hide();

        var target = _dragging;
        var zone = _zone;
        var screen = _zoneScreen;
        var before = _startBounds;
        _dragging = IntPtr.Zero;
        _zone = null;

        // Esc cancels a drag in Windows; respect that.
        if (zone is null || (Native.GetAsyncKeyState((int)Keys.Escape) & 0x8000) != 0) return;

        // Wait a moment so the app finishes its own move loop (and Windows' built-in Snap, if on),
        // then apply ours. Applying is idempotent, so doing it a second time just wins any race.
        RunLater(40, () => _windows.Apply(target, zone.Value, screen, before));
        RunLater(250, () => _windows.Apply(target, zone.Value, screen, before));
    }

    private void Track()
    {
        if (_dragging == IntPtr.Zero) return;
        var s = _settings();
        var p = Native.CursorPosition();
        var screen = Screen.FromPoint(p);
        var b = screen.Bounds;

        var zone = Layout.ZoneAt(p, b, s.EdgeThreshold, s.CornerSize, edge => SharedEdge(b, p, edge));
        if (zone == _zone && screen.DeviceName == _zoneScreen?.DeviceName) return;

        _zone = zone;
        _zoneScreen = screen;

        if (zone is null || !s.ShowPreview) { _overlay.Hide(); return; }
        var rect = Layout.Compute(zone.Value, screen.WorkingArea, _startBounds, s.Gap);
        if (rect is null) { _overlay.Hide(); return; }
        _overlay.ShowAt(rect.Value, s.GetPreviewColor());
    }

    /// <summary>True if another monitor sits just past this edge (so the cursor can travel through it).</summary>
    private static bool SharedEdge(Rectangle b, Point p, AnchorStyles edge)
    {
        var probe = edge switch
        {
            AnchorStyles.Left => new Point(b.Left - 2, p.Y),
            AnchorStyles.Right => new Point(b.Right + 1, p.Y),
            AnchorStyles.Top => new Point(p.X, b.Top - 2),
            _ => new Point(p.X, b.Bottom + 1),
        };
        return Screen.AllScreens.Any(sc => sc.Bounds.Contains(probe));
    }

    /// <summary>Asks the window what's under the cursor; a border means the user is resizing.</summary>
    private static bool IsResizeDrag(IntPtr hwnd)
    {
        var p = Native.CursorPosition();
        var lParam = (IntPtr)((p.Y & 0xFFFF) << 16 | (p.X & 0xFFFF));
        var ok = Native.SendMessageTimeout(hwnd, Native.WM_NCHITTEST, IntPtr.Zero, lParam,
            Native.SMTO_ABORTIFHUNG, 50, out var result);
        if (ok == IntPtr.Zero) return false; // no answer: assume it's a move
        int hit = result.ToInt32();
        return hit >= Native.HTLEFT && hit <= Native.HTBORDER;
    }

    private static void RunLater(int ms, Action action)
    {
        var t = new System.Windows.Forms.Timer { Interval = ms };
        t.Tick += (_, _) => { t.Stop(); t.Dispose(); action(); };
        t.Start();
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) Native.UnhookWinEvent(_hook);
        _poll.Dispose();
        _overlay.Dispose();
    }
}
