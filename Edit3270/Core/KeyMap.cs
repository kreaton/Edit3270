namespace Edit3270.Core;

/// <summary>What PF1 to PF24 do in one of the two styles: the built-in commands, and those the user assigned instead.</summary>
public sealed class KeyMap
{
    public const int Count = 24, MaxLength = 32;

    readonly string[] _defaults;
    readonly Dictionary<string, string> _names;
    readonly SortedDictionary<int, string> _own = [];

    /// <summary>Raised with the key and its new command, or null when it is back to the built-in one.</summary>
    public event Action<int, string?>? Changed;

    KeyMap(string[] defaults, Dictionary<string, string> names) { _defaults = defaults; _names = names; }

    public static KeyMap Ispf() => new(
        ["HELP", "SPLIT", "END", "RETURN", "RFIND", "RCHANGE", "UP", "DOWN", "SWAP", "LEFT", "RIGHT", "RETRIEVE"],
        new() { ["SPLIT"] = "Files" });

    public static KeyMap Xedit() => new(
        ["HELP", "LINEADD", "QUIT", "TABKEY", "RFIND", "RCHANGE", "BACKWARD", "FORWARD", "=", "RGTLEFT", "SPLTJOIN", "CURSOR"],
        new() { ["LINEADD"] = "Add", ["RFIND"] = "Find", ["RCHANGE"] = "Chg", ["BACKWARD"] = "Bk", ["FORWARD"] = "Fw", ["SPLTJOIN"] = "Splt/Join" });

    public string this[int key] => _own.GetValueOrDefault(key) ?? Default(key);

    /// <summary>PF13 to PF24 start out the same as PF1 to PF12.</summary>
    string Default(int key) => _defaults[(key - 1) % 12];

    public bool IsOwn(int key) => _own.ContainsKey(key);

    /// <summary>Assigns a command. An empty one brings the built-in command back.</summary>
    public void Set(int key, string command)
    {
        if (key is < 1 or > Count) throw new CommandError("Use PF1 to PF24");
        command = command.Trim();
        if (command.Length > MaxLength) throw new CommandError($"A key holds {MaxLength} characters at most");
        if (IsLineCommand(command) || command.All(char.IsAsciiLetter)) command = command.ToUpperInvariant();
        if (command == "" || command == Default(key)) { if (_own.Remove(key)) Changed?.Invoke(key, null); return; }
        if (_own.GetValueOrDefault(key) == command) return;
        _own[key] = command;
        Changed?.Invoke(key, command);
    }

    public void Reset() { foreach (int key in _own.Keys.ToList()) Set(key, ""); }

    /// <summary>Reads 12, F12 or PF12.</summary>
    public static int Number(string text)
    {
        var t = text.ToUpperInvariant();
        t = t.StartsWith("PF") ? t[2..] : t.StartsWith('F') ? t[1..] : t;
        return int.TryParse(t, out int n) && n is >= 1 and <= Count ? n : throw new CommandError("Use PF1 to PF24");
    }

    /// <summary>:TS is a line command for the line with the cursor. :20 is not: in XEDIT that goes to line 20.</summary>
    public static bool IsLineCommand(string command) => command.Length > 1 && command[0] == ':' && !char.IsAsciiDigit(command[1]);

    /// <summary>The short name shown on the bottom rows of the screen.</summary>
    public string Label(int key)
    {
        var c = this[key];
        if (_names.TryGetValue(c, out var name)) return name;
        if (c == "NOP") return "";
        if (c.Length > 1 && c.All(char.IsAsciiLetter)) c = c[0] + c[1..].ToLowerInvariant();
        return c.Length > 8 ? c[..8].TrimEnd() : c;
    }
}
