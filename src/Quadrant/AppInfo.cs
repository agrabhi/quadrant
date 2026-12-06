using System.Reflection;

namespace Quadrant;

/// <summary>Name, version and release channel (e.g. Beta), read from the assembly so the
/// .csproj / build is the single source of truth.</summary>
internal static class AppInfo
{
    private static readonly Assembly Asm = typeof(AppInfo).Assembly;

    /// <summary>e.g. "0.1.12".</summary>
    public static string Version { get; } = Asm.GetName().Version?.ToString(3) ?? "0.0.0";

    /// <summary>e.g. "Beta", or "" for a regular release. Comes from &lt;ReleaseChannel&gt; in the .csproj.</summary>
    public static string Channel { get; } = ReadChannel();

    /// <summary>"Quadrant Beta" (or just "Quadrant").</summary>
    public static string Title => Channel.Length == 0 ? "Quadrant" : $"Quadrant {Channel}";

    /// <summary>Full product name, as reserved in the Microsoft Store.</summary>
    public const string ProductName = "Quadrant Window Manager";

    /// <summary>"Quadrant Window Manager 0.1.12 Beta".</summary>
    public static string NameAndVersion => Channel.Length == 0 ? $"{ProductName} {Version}" : $"{ProductName} {Version} {Channel}";

    private static string ReadChannel()
    {
        var info = Asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        int dash = info.IndexOf('-');
        if (dash < 0) return "";
        var channel = info[(dash + 1)..].Split('+', '.')[0];
        return channel.Length == 0 ? "" : char.ToUpperInvariant(channel[0]) + channel[1..];
    }
}
