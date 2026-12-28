namespace Edit3270.Core;

/// <summary>Entry panel plus file list, after ISPF options 2 and 3.4.</summary>
public sealed class FileListPanel(Host host, string directory) : IPanel
{
    string _dir = Path.GetFullPath(directory), _msg = "";
    List<(string Name, bool IsDir, long Size, DateTime Time)> _rows = [];
    int _top;
    public bool Dirty => false;
    public string DirectoryPath => _dir;

    void Load()
    {
        try
        {
            var d = new DirectoryInfo(_dir);
            var rows = new List<(string, bool, long, DateTime)>();
            if (d.Parent is not null) rows.Add(("..", true, 0, default));
            rows.AddRange(d.EnumerateDirectories().OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => (x.Name, true, 0L, x.LastWriteTime)));
            rows.AddRange(d.EnumerateFiles().OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => (x.Name, false, x.Length, x.LastWriteTime)));
            _rows = rows;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _rows = [("..", true, 0, default)]; _msg = "Cannot list directory"; }
        _top = Math.Clamp(_top, 0, Math.Max(0, _rows.Count - 1));
    }

    int ListRow => 9;
    int Page(Screen s) => s.Rows - ListRow - 1;

    public void Render(Screen s)
    {
        Load();
        s.Put(1, 0, new string('─', s.Cols), Hue.Blue);
        s.Put(2, (s.Cols - 16) / 2, "Edit Entry Panel", Hue.White);
        var right = _msg != "" ? _msg : $"Row {(_rows.Count == 0 ? 0 : _top + 1)} of {_rows.Count}";
        s.Put(2, s.Cols - right.Length - 1, right, _msg != "" ? Hue.Yellow : Hue.Blue);
        s.Put(3, 1, "Command ===>", Hue.Green);
        s.AddField(FieldKind.Command, 3, 14, s.Cols - 15, "", Hue.Turquoise);
        s.Put(5, 1, "Directory . .", Hue.Green);
        s.AddField(FieldKind.Directory, 5, 15, s.Cols - 16, _dir, Hue.Turquoise, 0, true);
        s.Put(6, 1, "File name . .", Hue.Green);
        s.AddField(FieldKind.FileName, 6, 15, s.Cols - 16, "", Hue.Turquoise, 0, true);
        s.Put(8, 1, "S", Hue.White); s.Put(8, 3, "Name", Hue.White);
        s.Put(8, s.Cols - 32, "       Size", Hue.White); s.Put(8, s.Cols - 18, "Changed", Hue.White);
        for (int i = 0; i < Page(s) && _top + i < _rows.Count; i++)
        {
            var r = _rows[_top + i]; int y = ListRow + i;
            s.AddField(FieldKind.Select, y, 1, 1, "", Hue.Turquoise, _top + i, true);
            int w = s.Cols - 36;
            s.Put(y, 3, r.Name.Length > w ? r.Name[..(w - 1)] + "+" : r.Name, r.IsDir ? Hue.White : Hue.Green);
            s.Put(y, s.Cols - 32, r.IsDir ? "      <DIR>" : r.Size.ToString().PadLeft(11), Hue.Blue);
            if (r.Time != default) s.Put(y, s.Cols - 18, r.Time.ToString("yyyy/MM/dd HH:mm"), Hue.Blue);
        }
        s.Put(s.Rows - 1, 1, "S Edit  X XEDIT  V View     F1=Help  F3=Exit  F7=Up  F8=Down  F9=Swap", Hue.Blue);
        if (_home) { var f = s.Fields.First(x => x.Kind == FieldKind.FileName); s.Row = f.Row; s.Col = f.Col; _home = false; }
        _msg = "";
    }
    bool _home = true;

    public void Process(Screen s, Aid aid)
    {
        try { Handle(s, aid); } catch (CommandError e) { _msg = e.Message; }
    }

    void Handle(Screen s, Aid aid)
    {
        switch (aid.Unshifted())
        {
            case Aid.PF1: host.ShowHelp(); return;
            case Aid.PF3 or Aid.PF4: host.Exit?.Invoke(); return;
            case Aid.PF7: _top = Math.Max(0, _top - Page(s)); return;
            case Aid.PF8: if (_top + Page(s) < _rows.Count) _top += Page(s); return;
            case Aid.PF9 or Aid.PF2: host.Swap(); return;
            case not Aid.Enter: _msg = "Key not active here"; return;
        }
        string Get(FieldKind k) => s.Read(s.Fields.First(f => f.Kind == k)).Trim();
        var cmd = Get(FieldKind.Command);
        var dir = Get(FieldKind.Directory);
        if (dir != "" && dir != _dir)
        {
            if (dir == "~" || dir.StartsWith("~/") || dir.StartsWith("~\\")) dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + dir[1..];
            var full = Path.GetFullPath(dir, _dir);
            if (!Directory.Exists(full)) throw new CommandError("Directory not found");
            Go(full);
        }
        var name = Get(FieldKind.FileName);
        if (cmd != "") { Command(cmd); return; }
        if (name != "") { host.Open(Path.Combine(_dir, name)); _home = true; return; }
        foreach (var f in s.Fields.Where(f => f.Kind == FieldKind.Select && f.Modified).ToList())
        {
            var c = s.Read(f).Trim().ToUpperInvariant();
            if (c != "" && Select(_rows[f.Tag], c)) return;
        }
        int at = s.Row - ListRow + _top;
        if (s.Row >= ListRow && at < _rows.Count && s.Row < s.Rows - 1 && !s.Fields.Any(f => f.Kind == FieldKind.Select && f.Modified)) Select(_rows[at], "S");
    }

    /// <summary>Lists another directory.</summary>
    public void Go(string dir) { _dir = dir; _top = 0; _home = true; }

    /// <summary>True when the selection changed directory, so the rest of the rows are stale.</summary>
    bool Select((string Name, bool IsDir, long, DateTime) r, string c)
    {
        if (c is not ("S" or "E" or "V" or "B" or "X" or "/")) throw new CommandError($"Invalid selection {c}");
        var p = Path.GetFullPath(Path.Combine(_dir, r.Name));
        if (r.IsDir) { Go(p); return true; }
        var e = host.Open(p, c is "V" or "B");
        if (c == "X") e.Xedit = true;
        return false;
    }

    void Command(string cmd)
    {
        var p = cmd.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var arg = p.Length > 1 ? p[1].Trim().Trim('"') : "";
        switch (p[0].ToUpperInvariant())
        {
            case "HELP": host.ShowHelp(); break;
            case "END" or "EXIT" or "X" or "QUIT" or "=X" or "RETURN": host.Exit?.Invoke(); break;
            case "SWAP": host.Swap(); break;
            case "KEYS": host.EditKeys(host.XeditDefault); break;
            case "SAMPLES": host.ShowSamples(); break;
            case "MODEL": host.SetModel(arg); break;
            case "COLOR" or "COLOUR": host.Look = EditorSession.ParseLook(arg); break;
            case "XEDIT" when arg == "": host.XeditDefault = true; _msg = "Files open in XEDIT"; break;
            case "ISPF" when arg == "": host.XeditDefault = false; _msg = "Files open in ISPF"; break;
            case "EDIT" or "E" or "XEDIT" or "VIEW" or "V" or "BROWSE" when arg != "":
                var e = host.Open(Path.Combine(_dir, arg), p[0].ToUpperInvariant()[0] is 'V' or 'B');
                if (p[0].Equals("XEDIT", StringComparison.OrdinalIgnoreCase)) e.Xedit = true;
                break;
            case "L" or "LOCATE":
                int i = _rows.FindIndex(r => r.Name.StartsWith(arg, StringComparison.OrdinalIgnoreCase));
                if (i < 0) throw new CommandError("Not found");
                _top = i; break;
            default: throw new CommandError("Invalid command");
        }
    }
}
