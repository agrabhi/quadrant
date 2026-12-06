using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace Quadrant;

/// <summary>
/// Knows whether Quadrant runs as a Microsoft Store (MSIX) package or as a plain .exe,
/// and handles the two things that differ: where settings live and how "Start with Windows" works.
/// </summary>
internal static class Packaging
{
    private const int APPMODEL_ERROR_NO_PACKAGE = 15700;
    private const string StartupTaskId = "QuadrantStartup"; // must match packaging/AppxManifest.xml
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "Quadrant";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFamilyName(ref int length, StringBuilder? name);

    /// <summary>The package family name when installed from the Store, otherwise null.</summary>
    public static string? FamilyName { get; } = ReadFamilyName();

    public static bool IsPackaged => FamilyName is not null;

    private static string? ReadFamilyName()
    {
        try
        {
            int length = 0;
            if (GetCurrentPackageFamilyName(ref length, null) == APPMODEL_ERROR_NO_PACKAGE) return null;
            var sb = new StringBuilder(length);
            return GetCurrentPackageFamilyName(ref length, sb) == 0 ? sb.ToString() : null;
        }
        catch { return null; } // very old Windows: never packaged
    }

    /// <summary>Settings folder. Store installs use the package's own LocalState folder, which is a real
    /// path on disk, so Notepad (opened by "Edit Settings…") sees the same file the app does.</summary>
    public static string SettingsFolder => IsPackaged
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", FamilyName!, "LocalState")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Quadrant");

    // ---- Start with Windows ----
    // Store apps can't use the registry Run key (their registry writes are private to the package),
    // so they use the StartupTask declared in the package manifest instead.

    public static async Task<bool> IsStartupEnabledAsync()
    {
        if (IsPackaged)
        {
            var task = await Windows.ApplicationModel.StartupTask.GetAsync(StartupTaskId);
            return task.State is Windows.ApplicationModel.StartupTaskState.Enabled
                or Windows.ApplicationModel.StartupTaskState.EnabledByPolicy;
        }
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is string;
    }

    /// <summary>Turns startup on or off. Returns null on success, otherwise a message for the user.</summary>
    public static async Task<string?> SetStartupAsync(bool enabled)
    {
        try
        {
            if (IsPackaged)
            {
                var task = await Windows.ApplicationModel.StartupTask.GetAsync(StartupTaskId);
                if (!enabled) { task.Disable(); return null; }
                var state = await task.RequestEnableAsync();
                return state switch
                {
                    Windows.ApplicationModel.StartupTaskState.Enabled or
                    Windows.ApplicationModel.StartupTaskState.EnabledByPolicy => null,
                    Windows.ApplicationModel.StartupTaskState.DisabledByUser =>
                        "Startup was turned off in Task Manager. Turn Quadrant on under Task Manager → Startup apps.",
                    _ => "Startup is turned off by your organization's policy.",
                };
            }

            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) key.SetValue(RunValue, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(RunValue, throwOnMissingValue: false);
            return null;
        }
        catch (Exception ex)
        {
            return $"Couldn't change the startup setting: {ex.Message}";
        }
    }
}
