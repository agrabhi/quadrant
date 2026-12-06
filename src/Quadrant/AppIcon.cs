namespace Quadrant;

internal static class AppIcon
{
    /// <summary>Uses the icon embedded in Quadrant.exe; falls back to a drawn 2×2 grid.</summary>
    public static Icon Load()
    {
        try
        {
            if (Environment.ProcessPath is { } exe && Icon.ExtractAssociatedIcon(exe) is { } icon)
                return new Icon(icon, SystemInformation.SmallIconSize);
        }
        catch { /* fall through */ }
        return Drawn();
    }

    private static Icon Drawn()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var b = new SolidBrush(Color.FromArgb(0x3B, 0x82, 0xF6));
            g.FillRectangle(b, 3, 3, 12, 12);
            g.FillRectangle(b, 17, 3, 12, 12);
            g.FillRectangle(b, 3, 17, 12, 12);
            using var b2 = new SolidBrush(Color.FromArgb(0x93, 0xC5, 0xFD));
            g.FillRectangle(b2, 17, 17, 12, 12);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
