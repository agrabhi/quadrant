namespace Quadrant;

/// <summary>Pure geometry: given an action and a monitor work area, where should the window go?
/// No Win32 calls here, so this is the easy part to unit test.</summary>
public static class Layout
{
    public static Rectangle? Compute(SnapAction action, Rectangle workArea, Rectangle current, int gap)
    {
        var wa = workArea;
        int x = wa.X, y = wa.Y, w = wa.Width, h = wa.Height;
        int hw = w / 2, hh = h / 2, tw = w / 3;

        Rectangle? r = action switch
        {
            SnapAction.LeftHalf => new Rectangle(x, y, hw, h),
            SnapAction.RightHalf => new Rectangle(x + hw, y, w - hw, h),
            SnapAction.TopHalf => new Rectangle(x, y, w, hh),
            SnapAction.BottomHalf => new Rectangle(x, y + hh, w, h - hh),
            SnapAction.TopLeft => new Rectangle(x, y, hw, hh),
            SnapAction.TopRight => new Rectangle(x + hw, y, w - hw, hh),
            SnapAction.BottomLeft => new Rectangle(x, y + hh, hw, h - hh),
            SnapAction.BottomRight => new Rectangle(x + hw, y + hh, w - hw, h - hh),
            SnapAction.LeftThird => new Rectangle(x, y, tw, h),
            SnapAction.CenterThird => new Rectangle(x + tw, y, tw, h),
            SnapAction.RightThird => new Rectangle(x + 2 * tw, y, w - 2 * tw, h),
            SnapAction.LeftTwoThirds => new Rectangle(x, y, 2 * tw, h),
            SnapAction.RightTwoThirds => new Rectangle(x + tw, y, w - tw, h),
            SnapAction.CenterTwoThirds => new Rectangle(x + w / 6, y, w - 2 * (w / 6), h),
            SnapAction.Maximize => wa,
            SnapAction.AlmostMaximize => Centered(wa, (int)(w * 0.9), (int)(h * 0.9)),
            SnapAction.Center => Centered(wa, Math.Min(current.Width, w), Math.Min(current.Height, h)),
            _ => null,
        };

        if (r is null) return null;
        // Center keeps the window's own size, so no gap there.
        return action == SnapAction.Center ? r : ApplyGap(r.Value, wa, gap);
    }

    /// <summary>For actions on the left or right edge: which way to hop to the next monitor when the
    /// action is repeated, and the mirrored action to apply there. Null for other actions.</summary>
    public static (int Direction, SnapAction Mirror)? CrossMonitor(SnapAction a) => a switch
    {
        SnapAction.LeftHalf => (-1, SnapAction.RightHalf),
        SnapAction.RightHalf => (+1, SnapAction.LeftHalf),
        SnapAction.TopLeft => (-1, SnapAction.TopRight),
        SnapAction.BottomLeft => (-1, SnapAction.BottomRight),
        SnapAction.TopRight => (+1, SnapAction.TopLeft),
        SnapAction.BottomRight => (+1, SnapAction.BottomLeft),
        _ => null,
    };

    /// <summary>Which drag-to-snap zone (if any) the cursor is in.
    /// <paramref name="blocked"/> says whether a given edge is shared with another monitor
    /// (those edges are ignored so dragging between monitors doesn't snap).</summary>
    public static SnapAction? ZoneAt(Point p, Rectangle b, int threshold, int corner, Func<AnchorStyles, bool> blocked)
    {
        bool l = p.X <= b.Left + threshold && !blocked(AnchorStyles.Left);
        bool r = p.X >= b.Right - 1 - threshold && !blocked(AnchorStyles.Right);
        bool t = p.Y <= b.Top + threshold && !blocked(AnchorStyles.Top);
        bool btm = p.Y >= b.Bottom - 1 - threshold && !blocked(AnchorStyles.Bottom);

        bool nearTop = p.Y < b.Top + corner, nearBottom = p.Y > b.Bottom - corner;
        bool nearLeft = p.X < b.Left + corner, nearRight = p.X > b.Right - corner;

        if (l) return nearTop ? SnapAction.TopLeft : nearBottom ? SnapAction.BottomLeft : SnapAction.LeftHalf;
        if (r) return nearTop ? SnapAction.TopRight : nearBottom ? SnapAction.BottomRight : SnapAction.RightHalf;
        if (t) return nearLeft ? SnapAction.TopLeft : nearRight ? SnapAction.TopRight : SnapAction.Maximize;
        if (btm)
        {
            if (nearLeft) return SnapAction.BottomLeft;
            if (nearRight) return SnapAction.BottomRight;
            double fx = (double)(p.X - b.Left) / b.Width;
            return fx < 1.0 / 3 ? SnapAction.LeftThird : fx < 2.0 / 3 ? SnapAction.CenterThird : SnapAction.RightThird;
        }
        return null;
    }

    /// <summary>Moves a rectangle to another work area, keeping its relative position and size.</summary>
    public static Rectangle MapToWorkArea(Rectangle r, Rectangle from, Rectangle to)
    {
        double sx = (double)to.Width / from.Width, sy = (double)to.Height / from.Height;
        int nx = to.X + (int)Math.Round((r.X - from.X) * sx);
        int ny = to.Y + (int)Math.Round((r.Y - from.Y) * sy);
        int nw = (int)Math.Round(r.Width * sx), nh = (int)Math.Round(r.Height * sy);
        nw = Math.Min(nw, to.Width);
        nh = Math.Min(nh, to.Height);
        nx = Math.Clamp(nx, to.Left, to.Right - nw);
        ny = Math.Clamp(ny, to.Top, to.Bottom - nh);
        return new Rectangle(nx, ny, nw, nh);
    }

    private static Rectangle Centered(Rectangle wa, int width, int height) =>
        new(wa.X + (wa.Width - width) / 2, wa.Y + (wa.Height - height) / 2, width, height);

    /// <summary>Gap of <paramref name="gap"/> px at the screen edges and between neighbouring windows
    /// (half the gap on each side of a shared edge, so two windows end up exactly one gap apart).</summary>
    private static Rectangle ApplyGap(Rectangle r, Rectangle wa, int gap)
    {
        if (gap <= 0) return r;
        int half = gap / 2;
        int left = r.Left == wa.Left ? gap : half;
        int top = r.Top == wa.Top ? gap : half;
        int right = r.Right == wa.Right ? gap : gap - half;
        int bottom = r.Bottom == wa.Bottom ? gap : gap - half;
        return Rectangle.FromLTRB(r.Left + left, r.Top + top, r.Right - right, r.Bottom - bottom);
    }

    public static bool RoughlyEqual(Rectangle a, Rectangle b, int tolerance = 4) =>
        Math.Abs(a.X - b.X) <= tolerance && Math.Abs(a.Y - b.Y) <= tolerance &&
        Math.Abs(a.Width - b.Width) <= tolerance && Math.Abs(a.Height - b.Height) <= tolerance;
}
