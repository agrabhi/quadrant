namespace Quadrant;

/// <summary>A translucent, click-through rectangle that shows where a dragged window will land.</summary>
public sealed class PreviewOverlay : Form
{
    private Color _accent = Color.FromArgb(0x3B, 0x82, 0xF6);

    public PreviewOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Opacity = 0.35;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // Never takes focus, never shows in Alt+Tab, and mouse clicks pass straight through.
            cp.ExStyle |= (int)(Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE |
                                Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED | Native.WS_EX_TOPMOST);
            return cp;
        }
    }

    public void ShowAt(Rectangle bounds, Color accent)
    {
        _accent = accent;
        BackColor = accent;
        Bounds = Rectangle.Inflate(bounds, -4, -4); // small inset reads better than edge-to-edge
        if (!Visible) Show();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(ControlPaint.Dark(_accent, 0.2f), 6);
        e.Graphics.DrawRectangle(pen, 3, 3, ClientSize.Width - 6, ClientSize.Height - 6);
    }
}
