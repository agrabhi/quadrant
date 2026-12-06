namespace Quadrant;

public enum SnapAction
{
    LeftHalf,
    RightHalf,
    TopHalf,
    BottomHalf,
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
    LeftThird,
    CenterThird,
    RightThird,
    LeftTwoThirds,
    RightTwoThirds,
    CenterTwoThirds,
    Maximize,
    AlmostMaximize,
    Center,
    Restore,
    NextDisplay,
    PreviousDisplay,
}

public static class SnapActionInfo
{
    public static string DisplayName(SnapAction a) => a switch
    {
        SnapAction.LeftHalf => "Left Half",
        SnapAction.RightHalf => "Right Half",
        SnapAction.TopHalf => "Top Half",
        SnapAction.BottomHalf => "Bottom Half",
        SnapAction.TopLeft => "Top Left",
        SnapAction.TopRight => "Top Right",
        SnapAction.BottomLeft => "Bottom Left",
        SnapAction.BottomRight => "Bottom Right",
        SnapAction.LeftThird => "Left Third",
        SnapAction.CenterThird => "Center Third",
        SnapAction.RightThird => "Right Third",
        SnapAction.LeftTwoThirds => "Left Two Thirds",
        SnapAction.RightTwoThirds => "Right Two Thirds",
        SnapAction.CenterTwoThirds => "Center Two Thirds",
        SnapAction.Maximize => "Maximize",
        SnapAction.AlmostMaximize => "Almost Maximize",
        SnapAction.Center => "Center",
        SnapAction.Restore => "Restore",
        SnapAction.NextDisplay => "Next Display",
        SnapAction.PreviousDisplay => "Previous Display",
        _ => a.ToString(),
    };

    /// <summary>Actions that change a window's size (skipped for fixed-size dialogs).</summary>
    public static bool Resizes(SnapAction a) =>
        a is not (SnapAction.Center or SnapAction.Restore or SnapAction.NextDisplay or SnapAction.PreviousDisplay);

    /// <summary>Groups used to lay out the tray menu, with a separator between each group.</summary>
    public static readonly SnapAction[][] MenuGroups =
    {
        new[] { SnapAction.LeftHalf, SnapAction.RightHalf, SnapAction.TopHalf, SnapAction.BottomHalf },
        new[] { SnapAction.TopLeft, SnapAction.TopRight, SnapAction.BottomLeft, SnapAction.BottomRight },
        new[] { SnapAction.LeftThird, SnapAction.CenterThird, SnapAction.RightThird, SnapAction.LeftTwoThirds, SnapAction.CenterTwoThirds, SnapAction.RightTwoThirds },
        new[] { SnapAction.Maximize, SnapAction.AlmostMaximize, SnapAction.Center, SnapAction.Restore },
        new[] { SnapAction.NextDisplay, SnapAction.PreviousDisplay },
    };
}
