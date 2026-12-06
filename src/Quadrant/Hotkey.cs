namespace Quadrant;

/// <summary>A parsed shortcut such as "Ctrl+Alt+Left".</summary>
public readonly record struct Hotkey(uint Modifiers, Keys Key)
{
    private static readonly Dictionary<string, Keys> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Enter"] = Keys.Enter, ["Return"] = Keys.Enter,
        ["Backspace"] = Keys.Back, ["Back"] = Keys.Back,
        ["Esc"] = Keys.Escape, ["Del"] = Keys.Delete, ["Ins"] = Keys.Insert,
        ["PgUp"] = Keys.PageUp, ["PgDn"] = Keys.PageDown,
        ["Space"] = Keys.Space,
        ["-"] = Keys.OemMinus, ["Minus"] = Keys.OemMinus,
        ["="] = Keys.Oemplus, ["Plus"] = Keys.Oemplus,
    };

    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        uint mods = 0;
        Keys? key = null;
        foreach (var raw in text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= Native.MOD_CONTROL; break;
                case "alt": mods |= Native.MOD_ALT; break;
                case "shift": mods |= Native.MOD_SHIFT; break;
                case "win": case "windows": mods |= Native.MOD_WIN; break;
                default:
                    if (key is not null) return false; // two non-modifier keys
                    if (Aliases.TryGetValue(raw, out var alias)) key = alias;
                    else if (raw.Length == 1 && char.IsDigit(raw[0])) key = Keys.D0 + (raw[0] - '0');
                    else if (Enum.TryParse<Keys>(raw, ignoreCase: true, out var k)) key = k;
                    else return false;
                    break;
            }
        }
        if (key is null || mods == 0) return false; // require at least one modifier
        hotkey = new Hotkey(mods, key.Value);
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if ((Modifiers & Native.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((Modifiers & Native.MOD_ALT) != 0) parts.Add("Alt");
        if ((Modifiers & Native.MOD_SHIFT) != 0) parts.Add("Shift");
        if ((Modifiers & Native.MOD_WIN) != 0) parts.Add("Win");
        parts.Add(Key switch
        {
            Keys.Back => "Backspace",
            Keys.Enter => "Enter",
            Keys.Left => "←", Keys.Right => "→", Keys.Up => "↑", Keys.Down => "↓",
            _ => Key.ToString(),
        });
        return string.Join("+", parts);
    }
}

/// <summary>Registers global hotkeys and raises <see cref="Pressed"/> when one fires.</summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private readonly Dictionary<int, SnapAction> _registered = new();
    private int _nextId = 1;

    public event Action<SnapAction>? Pressed;

    public HotkeyManager() => CreateHandle(new CreateParams { Caption = "QuadrantHotkeys" });

    /// <summary>Registers every hotkey in the settings. Returns human-readable problems (bad syntax or already in use).</summary>
    public List<string> RegisterAll(Settings settings)
    {
        UnregisterAll();
        var problems = new List<string>();
        foreach (var (name, text) in settings.Hotkeys)
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            if (!Enum.TryParse<SnapAction>(name, out var action)) { problems.Add($"Unknown action \"{name}\""); continue; }
            if (!Hotkey.TryParse(text, out var hk)) { problems.Add($"{SnapActionInfo.DisplayName(action)}: can't read \"{text}\""); continue; }

            int id = _nextId++;
            if (Native.RegisterHotKey(Handle, id, hk.Modifiers | Native.MOD_NOREPEAT, (uint)hk.Key))
                _registered[id] = action;
            else
                problems.Add($"{SnapActionInfo.DisplayName(action)}: {text} is already used by another app");
        }
        return problems;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered.Keys) Native.UnregisterHotKey(Handle, id);
        _registered.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY && _registered.TryGetValue(m.WParam.ToInt32(), out var action))
            Pressed?.Invoke(action);
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
