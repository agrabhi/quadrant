using System.Text.Json;
using System.Text.Json.Serialization;

namespace Quadrant;

/// <summary>User settings, stored as JSON in %APPDATA%\Quadrant\settings.json
/// (or the package's LocalState folder for Microsoft Store installs).</summary>
public sealed class Settings
{
    /// <summary>Snap a window by dragging it to a screen edge or corner.</summary>
    public bool DragToSnap { get; set; } = true;

    /// <summary>Show a translucent preview of where the window will land while dragging.</summary>
    public bool ShowPreview { get; set; } = true;

    /// <summary>How close (in pixels) the cursor must get to a screen edge to trigger drag snapping.</summary>
    public int EdgeThreshold { get; set; } = 6;

    /// <summary>Size (in pixels) of the corner areas that snap to quarters.</summary>
    public int CornerSize { get; set; } = 80;

    /// <summary>Gap in pixels around snapped windows. 0 = windows touch each other and the screen edges.</summary>
    public int Gap { get; set; } = 0;

    /// <summary>Preview colour as #RRGGBB.</summary>
    public string PreviewColor { get; set; } = "#3B82F6";

    /// <summary>Action name -> shortcut, e.g. "Ctrl+Alt+Left". Empty string disables a shortcut.</summary>
    public Dictionary<string, string> Hotkeys { get; set; } = DefaultHotkeys();

    public static Dictionary<string, string> DefaultHotkeys() => new()
    {
        [nameof(SnapAction.LeftHalf)] = "Ctrl+Alt+Left",
        [nameof(SnapAction.RightHalf)] = "Ctrl+Alt+Right",
        [nameof(SnapAction.TopHalf)] = "Ctrl+Alt+Up",
        [nameof(SnapAction.BottomHalf)] = "Ctrl+Alt+Down",
        [nameof(SnapAction.TopLeft)] = "Ctrl+Alt+U",
        [nameof(SnapAction.TopRight)] = "Ctrl+Alt+I",
        [nameof(SnapAction.BottomLeft)] = "Ctrl+Alt+J",
        [nameof(SnapAction.BottomRight)] = "Ctrl+Alt+K",
        [nameof(SnapAction.LeftThird)] = "Ctrl+Alt+D",
        [nameof(SnapAction.CenterThird)] = "Ctrl+Alt+F",
        [nameof(SnapAction.RightThird)] = "Ctrl+Alt+G",
        [nameof(SnapAction.LeftTwoThirds)] = "Ctrl+Alt+E",
        [nameof(SnapAction.RightTwoThirds)] = "Ctrl+Alt+T",
        [nameof(SnapAction.CenterTwoThirds)] = "Ctrl+Alt+R",
        [nameof(SnapAction.Maximize)] = "Ctrl+Alt+Enter",
        [nameof(SnapAction.AlmostMaximize)] = "Ctrl+Alt+M",
        [nameof(SnapAction.Center)] = "Ctrl+Alt+C",
        [nameof(SnapAction.Restore)] = "Ctrl+Alt+Back",
        [nameof(SnapAction.NextDisplay)] = "Ctrl+Alt+Shift+Right",
        [nameof(SnapAction.PreviousDisplay)] = "Ctrl+Alt+Shift+Left",
    };

    // ---- persistence ----

    public static string Folder => Packaging.SettingsFolder;
    public static string FilePath => Path.Combine(Folder, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Loads settings, creating the file with defaults if it doesn't exist.
    /// Returns an error message (and defaults) if the file can't be parsed.</summary>
    public static (Settings Settings, string? Error) Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                var fresh = new Settings();
                fresh.Save();
                return (fresh, null);
            }
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), JsonOptions) ?? new Settings();
            // Fill in any actions added in newer versions.
            foreach (var (k, v) in DefaultHotkeys())
                s.Hotkeys.TryAdd(k, v);
            return (s, null);
        }
        catch (Exception ex)
        {
            return (new Settings(), $"Couldn't read settings.json, using defaults.\n{ex.Message}");
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
    }

    public Color GetPreviewColor()
    {
        try { return ColorTranslator.FromHtml(PreviewColor); }
        catch { return Color.FromArgb(0x3B, 0x82, 0xF6); }
    }
}
