namespace Quadrant;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Only one copy may run: two copies would fight over the same hotkeys.
        using var mutex = new Mutex(initiallyOwned: true, @"Local\Quadrant.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            MessageBox.Show("Quadrant is already running. Look for its icon in the system tray.",
                "Quadrant", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Sets per-monitor DPI awareness (from the .csproj) so window coordinates are real pixels.
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (_, e) => LogError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => LogError(e.ExceptionObject as Exception);

        Application.Run(new TrayApp());
    }

    private static void LogError(Exception? ex)
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.AppendAllText(Path.Combine(Settings.Folder, "error.log"), $"[{DateTime.Now:u}] {ex}\n\n");
        }
        catch { /* nothing more we can do */ }
    }
}
