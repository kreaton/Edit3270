namespace Edit3270.Core;

public interface IPanel
{
    void Render(Screen s);
    void Process(Screen s, Aid aid);
    bool Dirty { get; }
}

public enum Look { Color, Green, Amber }

/// <summary>Whether F1 to F12 are PF13 to PF24: no, for the next one only, or until it is turned off.</summary>
public enum PfShift { Off, Once, Lock }

/// <summary>Owns the screen and the ring of open files. Knows nothing about the window.</summary>
public sealed class Host
{
    public Screen Screen { get; } = new(32, 80);
    public List<IPanel> Ring { get; } = [];
    public IPanel Active { get; private set; }
    public FileListPanel Files { get; }
    public List<string> Clip { get; set; } = [];
    public Look Look { get; set; } = Look.Color;
    public bool XeditDefault { get; set; }
    public bool ShowKeys { get; set; } = true;
    public KeyMap IspfKeys { get; } = KeyMap.Ispf();
    public KeyMap XeditKeys { get; } = KeyMap.Xedit();
    public PfShift PfShift { get; private set; }
    public Action<string>? ClipboardOut;
    public Action? Exit;
    bool _exitWhenEmpty;

    public Host(string? directory = null) { Files = new FileListPanel(this, directory ?? Environment.CurrentDirectory); Active = Files; }

    /// <summary>Opens the files, or lists the folder. With neither it lists the samples.</summary>
    public void Start(IReadOnlyCollection<string> files, bool view)
    {
        foreach (var f in files)
            if (Directory.Exists(f)) Files.Go(Path.GetFullPath(f)); else Open(f, view);
        if (files.Count == 0) ShowSamples();
        _exitWhenEmpty = Ring.Count > 0;
        if (Ring.Count > 0) Active = Ring[0];
        Refresh();
    }

    /// <summary>Opens a file, or switches to it if it is already in the ring. Throws CommandError.</summary>
    public EditorSession Open(string path, bool view = false)
    {
        string full;
        try { full = Path.GetFullPath(path); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException) { throw new CommandError("Invalid file name"); }
        if (Directory.Exists(full)) throw new CommandError("That is a directory");
        var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var s = Ring.OfType<EditorSession>().FirstOrDefault(x => string.Equals(x.FilePath, full, cmp));
        if (s is null)
        {
            try { s = EditorSession.FromFile(this, full, view); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new CommandError("Cannot open: " + e.Message); }
            s.Xedit = XeditDefault;
            Ring.Add(s);
        }
        Active = s;
        return s;
    }

    public void ShowHelp()
    {
        var h = Ring.OfType<EditorSession>().FirstOrDefault(x => x.IsHelp);
        if (h is null) { h = EditorSession.Help(this); Ring.Add(h); }
        h.ReturnTo = Active == h ? h.ReturnTo : Active;
        Active = h;
    }

    public void ShowFiles() => Active = Files;

    /// <summary>Shows the panel for changing the function keys of one style.</summary>
    public void EditKeys(bool xedit) => Active = new KeysPanel(this, xedit ? XeditKeys : IspfKeys, xedit ? "XEDIT" : "ISPF", Active);

    public void Leave(IPanel back) => Active = back;

    /// <summary>Shows the keys that F1 to F12 are now, and leaves anything typed but not yet sent alone.</summary>
    public void SetPfShift(PfShift shift)
    {
        PfShift = shift;
        if (Active is EditorSession e) e.RenderKeys(Screen);
    }

    /// <summary>The PF key for F1 to F12. The Shift key gives the other twelve, also while the shift is locked.</summary>
    public Aid PfKey(int n, bool shiftKey) => (Aid)(shiftKey != (PfShift != PfShift.Off) ? n + 12 : n);

    /// <summary>Page Up and Page Down, whatever PF7 and PF8 are assigned to.</summary>
    public void Page(bool up)
    {
        if (Active is EditorSession e) Run(e.Xedit ? up ? "BACKWARD" : "FORWARD" : up ? "UP" : "DOWN");
        else { Active.Process(Screen, up ? Aid.PF7 : Aid.PF8); Refresh(); }
    }

    /// <summary>Copies the sample files to Documents, where they can be edited, and lists them. Never overwrites one.</summary>
    public void ShowSamples()
    {
        string from = Path.Combine(AppContext.BaseDirectory, "samples");
        string to = Path.Combine(SamplesParent, "Edit3270 samples");
        try
        {
            if (!Directory.Exists(from)) throw new CommandError("Sample files not found");
            Directory.CreateDirectory(to);
            foreach (var f in Directory.EnumerateFiles(from))
            {
                string copy = Path.Combine(to, Path.GetFileName(f));
                if (File.Exists(copy)) continue;
                File.Copy(f, copy);
                File.SetLastWriteTimeUtc(copy, DateTime.UtcNow);      // the Linux package dates every file 1970
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new CommandError("Cannot copy the samples: " + e.Message); }
        Files.Go(to);
        Active = Files;
    }
    public string SamplesParent { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify);      // Linux: may not exist yet

    public void Swap()
    {
        if (Ring.Count == 0) return;
        int i = Ring.IndexOf(Active);
        Active = i < 0 ? Ring[0] : i == Ring.Count - 1 ? (_exitWhenEmpty ? Ring[0] : Files) : Ring[i + 1];
    }

    public void Close(IPanel p)
    {
        int i = Ring.IndexOf(p);
        Ring.Remove(p);
        if (p is EditorSession { ReturnTo: { } back } && (back == Files || Ring.Contains(back))) { Active = back; return; }
        if (Ring.Count == 0) { Active = Files; if (_exitWhenEmpty) Exit?.Invoke(); return; }
        Active = _exitWhenEmpty ? Ring[Math.Clamp(i - 1, 0, Ring.Count - 1)] : Files;
    }

    /// <summary>Menu word or function-key label under a protected screen position.</summary>
    public (string? Command, Aid? Key) HotspotAt(int row, int col)
    {
        if (Screen.At(row, col).Field != 0) return default;
        if (row >= Screen.Rows - 2)
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(Screen.RowText(row), @"\bF?(\d{1,2})=\S*(?: \S+)*?(?=\s+F?\d{1,2}=|\s{2,}|$)"))
                if (col >= m.Index && col < m.Index + m.Length && int.Parse(m.Groups[1].Value) is >= 1 and <= KeyMap.Count and var n) return (null, (Aid)n);
        if (row == 0 && Active is EditorSession { Xedit: false })
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(Screen.RowText(0), @"\w+"))
                if (col >= m.Index && col < m.Index + m.Length) return (m.Value.ToUpperInvariant(), null);
        return default;
    }

    public void Send(Aid aid)
    {
        if (aid == Aid.Enter && HotspotAt(Screen.Row, Screen.Col) is { Command: { } word }) { Screen.Home(); Run(word); return; }
        if (aid != Aid.Enter && PfShift == PfShift.Once) PfShift = PfShift.Off;
        Active.Process(Screen, aid); Refresh();
    }

    /// <summary>Runs a command as if typed, keeping whatever is on the screen.</summary>
    public void Run(string command)
    {
        if (Active is EditorSession e) { e.Process(Screen, Aid.Enter, command); Refresh(); }
    }

    public void Refresh()
    {
        Screen.Clear();
        Active.Render(Screen);
    }

    public void SetModel(string arg)
    {
        var (r, c) = arg.Trim().ToUpperInvariant() switch
        {
            "2" => (24, 80), "3" => (32, 80), "4" => (43, 80), "5" => (27, 132), "" => (32, 80), var x => ParseSize(x)
        };
        Screen.Resize(r, c);
    }

    /// <summary>Changes the screen size from outside the screen, keeping anything typed but not yet sent.</summary>
    public void SwitchModel(string model) { Run("NOP"); SetModel(model); Refresh(); }

    static (int, int) ParseSize(string s)
    {
        var p = s.Split([' ', 'X'], StringSplitOptions.RemoveEmptyEntries);
        if (p.Length == 2 && int.TryParse(p[0], out int r) && int.TryParse(p[1], out int c) && r is >= 24 and <= 100 && c is >= 80 and <= 250) return (r, c);
        throw new CommandError("MODEL 2, 3, 4, 5 or rows x cols (24x80 to 100x250)");
    }
}
