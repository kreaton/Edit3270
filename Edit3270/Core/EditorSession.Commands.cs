namespace Edit3270.Core;

/// <summary>Primary (command line) commands.</summary>
public sealed partial class EditorSession
{
    FindSpec? _find, _change;
    (long Id, int Col, int Len)? _hit;    // last string found, so RFIND moves on and RCHANGE changes it
    bool _wrap, _confirmCancel, _confirmSave;
    Snap _before = new([], 0);

    public static Look ParseLook(string a) => a.ToUpperInvariant() switch
    {
        "" or "COLOR" or "COLOUR" or "3279" or "ON" => Look.Color, "GREEN" or "3278" => Look.Green, "AMBER" or "3290" => Look.Amber,
        _ => throw new CommandError("COLOR COLOR, GREEN or AMBER")
    };

    static bool OnOff(string arg, bool now) => arg.ToUpperInvariant() switch { "" => !now, "ON" => true, "OFF" => false, _ => throw new CommandError("Use ON or OFF") };

    void NeedEdit() { if (View) throw new CommandError("Not allowed in VIEW"); }

    void Execute(string command, Screen s)
    {
        command = command.Trim();
        if (_xedit) { ExecuteXedit(command, s); return; }
        var p = command.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string verb = p[0].ToUpperInvariant(), arg = p.Length > 1 ? p[1].Trim() : "";
        if (verb is not ("CANCEL" or "CAN")) _confirmCancel = false;
        if (verb is not ("SAVE" or "END")) _confirmSave = false;
        if (Common(verb, arg, s)) return;
        switch (verb)
        {
            case "FIND" or "F": StartFind(arg, s); break;
            case "CHANGE" or "CHG" or "C": NeedEdit(); StartChange(arg, s); break;
            case "EXCLUDE" or "EXC" or "EX" or "X": Exclude(arg); break;
            case "FLIP": for (int i = 0; i < _lines.Count; i++) _lines[i] = _lines[i] with { Excluded = !_lines[i].Excluded }; break;
            case "DELETE" or "DEL": NeedEdit(); DeleteLines(arg); break;
            case "LOCATE" or "LOC" or "L": Locate(arg); break;
            case "UP" or "DOWN": Scroll(verb == "UP" ? -1 : 1, arg, s); break;
            case "END": End(); break;
            case "RETURN": End(); if (_host.Active != this) _host.ShowFiles(); break;
            case "CANCEL" or "CAN": Cancel(); break;
            case "CREATE" or "CRE" or "REPLACE" or "REPL" or "REP": Create(arg, verb[0] == 'R'); break;
            case "COPY": NeedEdit(); CopyFile(arg); break;
            case "XEDIT" when arg == "": Xedit = true; break;
            case "PROFILE" or "PROF" or "PR": Profile(); break;
            case "NUMBER" or "NUM": Say("Line numbers are never stored in the file"); break;
            case "TOP": _top = 0; break;
            case "BOTTOM" or "BOT": _top = Math.Max(0, Step(Bottom, -(LastRow(s) - FirstRow))); break;
            default:
                if (int.TryParse(verb, out _) || verb[0] == '.') { Locate(verb); break; }
                throw new CommandError($"Invalid command {verb}");
        }
    }

    /// <summary>Commands that work the same in both styles.</summary>
    bool Common(string verb, string arg, Screen s)
    {
        switch (verb)
        {
            case "HELP": _host.ShowHelp(); return true;
            case "KEYS": AssignKey(arg); return true;
            case "NOP": return true;
            case "SAVE": Save(arg); return true;
            case "UNDO": NeedEdit(); if (_state != _before.State) { _undo.Add(_before); _redo.Clear(); } Undo(false); return true;
            case "REDO": NeedEdit(); if (_state != _before.State) throw new CommandError("Nothing to redo"); Undo(true); return true;
            case "RFIND" or "RF": Repeat(s); return true;
            case "RCHANGE" or "RC":
                NeedEdit();
                if (_change is null) throw new CommandError("Enter a CHANGE command first");
                ChangeOne(_change, s, ""); return true;
            case "RESET" or "RES": Reset(arg); return true;
            case "LEFT" or "RIGHT": Sideways(verb == "LEFT" ? -1 : 1, arg, s); return true;
            case "SWAP" or "SWAPBAR": _host.Swap(); return true;
            case "SPLIT" or "FILES": _host.ShowFiles(); return true;
            case "EDIT" or "E" when arg != "": _host.Open(Relative(arg)); return true;
            case "VIEW" or "BROWSE" when arg != "": _host.Open(Relative(arg), true); return true;
            case "CAPS": _capsOn = OnOff(arg, _capsOn); Say("CAPS " + (_capsOn ? "ON" : "OFF")); return true;
            case "PRESERVE": _preserve = OnOff(arg, _preserve); Say("PRESERVE " + (_preserve ? "ON" : "OFF")); return true;
            case "HILITE" or "HI": _hiliteOn = arg.Equals("AUTO", StringComparison.OrdinalIgnoreCase) || OnOff(arg, _hiliteOn); Say($"HILITE {(_hiliteOn ? _hilite.Name : "OFF")}"); return true;
            case "PFSHOW": _host.ShowKeys = OnOff(arg, _host.ShowKeys); return true;
            case "MODEL": _host.SetModel(arg); return true;
            case "COLOR" or "COLOUR": _host.Look = ParseLook(arg); return true;
            case "COLS" or "COL":
                int at = Math.Clamp(_top - 1, 0, _lines.Count); _lines.Insert(at, new Line("", LineKind.Cols)); _blockState = null; if (_top == 0) _top = 1; return true;
            case "MASK":
                NeedEdit();
                if (arg.Equals("OFF", StringComparison.OrdinalIgnoreCase)) { _mask = ""; _lines.RemoveAll(l => l.Kind == LineKind.Mask); _blockState = null; Say("MASK OFF"); return true; }
                if (arg != "") throw new CommandError("MASK or MASK OFF");
                ShowMask(Math.Clamp(_top - 1, 0, _lines.Count)); if (_top == 0) _top = 1; return true;
            case "TABS" or "TAB": Tabs(arg); return true;
            case "SAMPLES": _host.ShowSamples(); return true;
            case "BOUNDS" or "BOUND" or "BNDS" or "BND":
                var b = arg.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
                if (b.Length == 0) { _boundL = _boundR = 0; Say("BOUNDS reset"); return true; }
                if (b.Length != 2 || !int.TryParse(b[0], out int l) || !int.TryParse(b[1], out int r) || l < 1 || r <= l) throw new CommandError("BOUNDS left right");
                _boundL = l; _boundR = r; Say($"BOUNDS {l} {r}"); return true;
            case "EXPAND": NeedEdit(); Expand(arg); return true;
            case "SORT": NeedEdit(); Sort(arg); return true;
            case "CUT": Cut(arg); return true;
            case "PASTE": NeedEdit(); Paste(); return true;
            case "RETRIEVE" or "?":
                if (_history.Count == 0) throw new CommandError("No commands to retrieve");
                _recall = _recall <= 0 ? _history.Count - 1 : _recall - 1;
                _keepCommand = _history[Math.Clamp(_recall, 0, _history.Count - 1)]; _wantCommand = true; _wantLine = 0; return true;
            default: return false;
        }
    }

    /// <summary>KEYS, KEYS 12, KEYS 12 command, KEYS RESET or KEYS RESET 12.</summary>
    void AssignKey(string arg)
    {
        if (arg == "") { _host.EditKeys(_xedit); return; }
        var p = arg.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        bool reset = p[0].Equals("RESET", StringComparison.OrdinalIgnoreCase);
        if (reset && p.Length == 1) { Keys.Reset(); Say("Built-in keys are back"); return; }
        int n = KeyMap.Number(p[reset ? 1 : 0].Trim());
        if (reset) Keys.Set(n, ""); else if (p.Length > 1) Keys.Set(n, p[1]);
        Say($"PF{n} is {Keys[n]}");
    }

    string Relative(string name)
    {
        name = name.Trim().Trim('"', '\'');
        try { return Path.GetFullPath(name, FilePath is null ? _host.Files.DirectoryPath : Path.GetDirectoryName(FilePath)!); }
        catch (ArgumentException) { throw new CommandError("Invalid file name"); }
    }

    // ---- files ----

    /// <summary>Returns false when the save needs confirming.</summary>
    public bool Save(string arg = "")
    {
        string? path = FilePath;
        bool other = false;
        if (arg != "") { path = Relative(arg); other = path != FilePath; }
        else NeedEdit();
        if (path is null) throw new CommandError("Use SAVE filename");
        if (Directory.Exists(path)) throw new CommandError("That is a directory");
        bool clash = other ? File.Exists(path) : File.Exists(path) && _format.Stamp != File.GetLastWriteTimeUtc(path);
        if (clash && !_confirmSave)
        {
            _confirmSave = true;
            Say(other ? "File exists - repeat SAVE to overwrite" : "Changed on disk - repeat SAVE to overwrite", true);
            _keepCommand = "SAVE " + arg;
            return false;
        }
        bool widened = _format.Encode([.. Data.Select(Stored)], out var bytes);
        File.WriteAllBytes(path, bytes);
        _confirmSave = false;
        if (!other || FilePath is null) { FilePath = path; _format.Stamp = File.GetLastWriteTimeUtc(path); _saved = _state; }
        Say(other ? $"Copy saved, {Data.Count()} lines" : widened ? "Saved as UTF-8" : $"{Data.Count()} lines saved");
        return true;
    }

    void End()
    {
        if (Dirty && !Save()) return;
        _host.Close(this);
    }

    void Cancel()
    {
        if (Dirty && !_confirmCancel) { _confirmCancel = true; _keepCommand = "CANCEL"; Say("Data changed - Enter again to discard", true); return; }
        _host.Close(this);
    }

    void Create(string arg, bool replace)
    {
        if (arg == "") throw new CommandError("Enter a file name");
        string path = Relative(arg);
        if (Directory.Exists(path)) throw new CommandError("That is a directory");
        if (File.Exists(path) && !replace) throw new CommandError("File exists - use REPLACE");
        var lines = _source?.Lines ?? throw new CommandError("Mark lines with C or M first");
        var (src, _) = _source.Value;
        lines = lines.Where(l => l.Kind == LineKind.Data).ToList();
        new FileFormat { Encoding = _format.Encoding, Eol = _format.Eol }.Encode([.. lines.Select(Stored)], out var bytes);
        File.WriteAllBytes(path, bytes);
        if (src.Name == "M") { NeedEdit(); RemoveRange(IndexOf(src.Start), IndexOf(src.End) - IndexOf(src.Start) + 1); }
        Say($"{lines.Count} lines written");
    }

    void CopyFile(string arg)
    {
        if (arg == "") throw new CommandError("COPY filename");
        string path = Relative(arg);
        if (!File.Exists(path)) throw new CommandError("File not found");
        Insert(FileFormat.Load(path).Item1.Select(l => l.Copy()).ToList());
    }

    void Insert(List<Line> add)
    {
        int at;
        if (_dest is { } d) at = d.Start == 0 ? 0 : d.Name == "B" ? IndexOf(d.Start) : IndexOf(d.End) + 1;
        else if (!Data.Any()) { at = 0; _lines.Clear(); }
        else if (_xedit) at = Math.Clamp(_top, 0, _lines.Count);
        else if (_curLine != 0) at = GroupEnd(IndexOf(_curLine)) + 1;
        else throw new CommandError("Mark the place with A or B");
        if (add.Count == 0) { Say("Nothing to insert"); return; }
        _lines.InsertRange(at, add); Touch();
        Want(add[0].Id, 0, true);
        Say($"{add.Count} lines inserted");
    }

    void Cut(string arg)
    {
        var (a, b) = LabelRange(FindSpec.Parse(arg, 0, null));
        var lines = (_source?.Lines ?? _lines.GetRange(a, Math.Max(0, b - a + 1))).Where(l => l.Kind == LineKind.Data).ToList();
        _host.Clip = lines.Select(l => Stored(l).Text).ToList();
        _host.ClipboardOut?.Invoke(string.Join(Environment.NewLine, _host.Clip));
        if (_source is { Op.Name: "M" } m) { NeedEdit(); RemoveRange(IndexOf(m.Op.Start), m.Lines.Count); }
        Say($"{lines.Count} lines {(_source is { Op.Name: "M" } ? "cut" : "copied")}");
    }

    void Paste()
    {
        if (_host.Clip.Count == 0) throw new CommandError("Clipboard is empty - CUT first");
        Insert(_host.Clip.Select(t => new Line(t)).ToList());
    }

    // ---- moving about ----

    void Scroll(int dir, string arg, Screen s)
    {
        int rows = LastRow(s) - FirstRow + 1 - (_xedit && _scale ? 1 : 0);
        string a = arg == "" ? _scroll : arg.ToUpperInvariant();
        if (a is "MAX" or "M") { _top = dir < 0 ? 0 : Math.Max(0, _xedit ? _lines.Count : Step(Bottom, 1 - rows)); return; }
        int n;
        if (a == "CSR" || a == "C")
        {
            int off = s.Row - FirstRow;
            n = dir > 0 ? (off > 0 && off < rows ? off : rows) : (off >= 0 && off < rows - 1 ? rows - 1 - off : rows);
        }
        else if (a is "PAGE" or "P") n = rows;
        else if (a is "HALF" or "H") n = rows / 2;
        else if (a is "DATA" or "D") n = rows - 1;
        else if (!int.TryParse(a, out n) || n < 0) throw new CommandError("Invalid scroll amount");
        _top = Step(_top, dir * n);
        if (_top >= Bottom && Bottom > 1) _top = Bottom;
    }

    void Sideways(int dir, string arg, Screen s)
    {
        int w = DataWidth(s);
        string a = arg == "" ? _scroll : arg.ToUpperInvariant();
        int n = a switch
        {
            "HALF" or "H" => w / 2, "MAX" or "M" => 1_000_000, "PAGE" or "P" or "DATA" or "D" => w,
            "CSR" or "C" => _curInData && s.Col > 8 && s.Col < s.Cols - 1 ? (dir > 0 ? s.Col - 8 : s.Cols - 1 - s.Col) : w,
            _ => arg != "" && int.TryParse(a, out int k) ? k : w
        };
        int longest = _lines.Count == 0 ? 0 : _lines.Max(l => l.Text.Length);
        _left = Math.Clamp(_left + dir * n, 0, a is "MAX" or "M" ? Math.Max(0, longest - w) : 32000);
    }

    int LabelIndex(string label)
    {
        var u = label.ToUpperInvariant();
        int first = _lines.FindIndex(l => l.Kind == LineKind.Data), last = _lines.FindLastIndex(l => l.Kind == LineKind.Data);
        int i = u switch { ".ZFIRST" or ".ZF" => first, ".ZLAST" or ".ZL" => last, ".ZCSR" => _curLine == 0 ? first : IndexOf(_curLine), _ => _lines.FindIndex(l => l.Label == u) };
        return i >= 0 ? i : throw new CommandError($"Label {u} not found");
    }

    (int A, int B) LabelRange(FindSpec f)
    {
        if (f.Label1 is null) return (0, _lines.Count - 1);
        int a = LabelIndex(f.Label1), b = f.Label2 is null ? a : LabelIndex(f.Label2);
        return a <= b ? (a, b) : (b, a);
    }

    void Locate(string arg)
    {
        if (arg == "") throw new CommandError("LOCATE line number or .label");
        int i;
        if (arg[0] == '.') i = LabelIndex(arg);
        else if (int.TryParse(arg, out int n)) i = Nth(n);
        else throw new CommandError("LOCATE line number or .label");
        _top = i + 1;
        if (i >= 0 && i < _lines.Count) Want(_lines[i].Id, 0, true);
    }

    /// <summary>List index of the n-th data line; -1 before the first, Count after the last.</summary>
    int Nth(int n)
    {
        if (n <= 0) return -1;
        for (int i = 0; i < _lines.Count; i++) if (_lines[i].Kind == LineKind.Data && --n == 0) return i;
        return _lines.Count - 1;
    }

    // ---- find, change, exclude ----

    bool InScope(int i, FindSpec f) => _lines[i].Kind == LineKind.Data && (f.Excluded is null || f.Excluded == _lines[i].Excluded);

    void Reveal(int i) { if (_lines[i].Excluded) _lines[i] = _lines[i] with { Excluded = false }; }

    void StartFind(string arg, Screen s)
    {
        if (arg == "") { Repeat(s); return; }
        var f = FindSpec.Parse(arg, 1, _find);
        if (!f.HasText) throw new CommandError("Enter a search string");
        _find = f; _hit = null; _wrap = false;
        FindOne(f, s, false);
    }

    void Repeat(Screen s)
    {
        if (_find is null) throw new CommandError("Enter a FIND command first");
        FindOne(_find, s, true);
    }

    /// <summary>Position the search starts from, as (line, column).</summary>
    (int Line, int Col) From(Screen s)
    {
        if (_curLine != 0 && IndexOf(_curLine) is var i and >= 0) return (i, _curInData ? _curCol : 0);
        return (Math.Clamp(_top - 1, 0, Math.Max(0, _lines.Count - 1)), 0);
    }

    (int Line, int Start, int Len)? Search(FindSpec f, string dir, int line, int col, bool inclusive)
    {
        var (a, b) = LabelRange(f);
        if (dir is "PREV" or "LAST")
        {
            for (int i = dir == "LAST" ? b : Math.Min(line, b); i >= a; i--)
            {
                if (!InScope(i, f)) continue;
                var h = f.Hits(_lines[i].Text, _boundL, _boundR);
                for (int k = h.Count - 1; k >= 0; k--) if (dir == "LAST" || i < line || h[k].Start < col) return (i, h[k].Start, h[k].Len);
            }
            return null;
        }
        bool fresh = dir is "FIRST" or "ALL";
        for (int i = fresh ? a : Math.Max(line, a); i <= b; i++)
        {
            if (!InScope(i, f)) continue;
            foreach (var (st, len) in f.Hits(_lines[i].Text, _boundL, _boundR))
                if (fresh || i > line || st > col || (inclusive && st == col)) return (i, st, len);
        }
        return null;
    }

    void FindOne(FindSpec f, Screen s, bool repeat)
    {
        string dir = repeat && f.Direction is "FIRST" or "ALL" && repeat ? "NEXT" : repeat && f.Direction == "LAST" ? "PREV" : f.Direction;
        int count = 0, lines = 0;
        if (dir == "ALL")
        {
            var (a, b) = LabelRange(f);
            for (int i = a; i <= b; i++)
            {
                if (!InScope(i, f)) continue;
                int c = f.Hits(_lines[i].Text, _boundL, _boundR).Count;
                if (c > 0) { count += c; lines++; }
            }
        }
        var (l, col) = From(s);
        if (_wrap && repeat) { (l, col) = dir == "PREV" ? (_lines.Count - 1, int.MaxValue) : (0, 0); }
        bool atHit = _hit is { } h && _curLine == h.Id && _curCol == h.Col && _curInData && !_wrap;
        var hit = _lines.Count == 0 ? null : Search(f, dir, l, col, !atHit);
        if (hit is null)
        {
            bool wrapped = _wrap && repeat; _wrap = false; _hit = null;
            if (!wrapped && dir is "NEXT" or "PREV" && !wrapped && Search(f, dir == "NEXT" ? "FIRST" : "LAST", 0, 0, true) is not null)
            {
                _wrap = true;
                Say(dir == "NEXT" ? "*Bottom of data reached*" : "*Top of data reached*");
                return;
            }
            Say($"No {f.Describe} found", true);
            return;
        }
        _wrap = false;
        if (dir == "ALL")
        {   // FIND ALL also brings every hit out of hiding
            var (a, b) = LabelRange(f);
            var show = Enumerable.Range(a, b - a + 1).Where(i => _lines[i].Excluded && InScope(i, f) && f.Hits(_lines[i].Text, _boundL, _boundR).Count > 0).ToList();
            show.ForEach(Reveal);
        }
        Reveal(hit.Value.Line);
        var id = _lines[hit.Value.Line].Id;
        _hit = (id, hit.Value.Start, hit.Value.Len);
        Want(id, hit.Value.Start);
        Say(dir == "ALL" ? $"{f.Describe} {count} times, {lines} lines" : $"{f.Describe} found");
    }

    void StartChange(string arg, Screen s)
    {
        if (arg == "") { if (_change is null) throw new CommandError("CHANGE from to"); ChangeOne(_change, s, ""); return; }
        var f = FindSpec.Parse(arg, 2, _change ?? _find);
        if (!f.HasTo) throw new CommandError("CHANGE needs two strings");
        _change = f; _find = f; _wrap = false;
        if (f.Direction == "ALL") { ChangeAll(f); return; }
        ChangeOne(f, s, f.Direction);
    }

    string Replace(FindSpec f, string text, int start, int len) => text[..start] + f.Replacement(text.Substring(start, len)) + text[(start + len)..];

    void ChangeAll(FindSpec f)
    {
        var (a, b) = LabelRange(f);
        ChangeRange(f, a, b, int.MaxValue);
    }

    void ChangeRange(FindSpec f, int a, int b, int perLine)
    {
        int count = 0, lines = 0, first = -1;
        for (int i = a; i <= b && i < _lines.Count; i++)
        {
            if (!InScope(i, f)) continue;
            var hits = f.Hits(_lines[i].Text, _boundL, _boundR);
            if (hits.Count > perLine) hits = hits.GetRange(0, perLine);
            if (hits.Count == 0) continue;
            string t = _lines[i].Text;
            for (int k = hits.Count - 1; k >= 0; k--) t = Replace(f, t, hits[k].Start, hits[k].Len);
            Update(i, t, true); Reveal(i);
            count += hits.Count; lines++; if (first < 0) first = i;
        }
        if (count == 0) { Say($"No {f.Describe} found", true); return; }
        if (!_xedit) Want(_lines[first].Id, f.Hits(_lines[first].Text).FirstOrDefault().Start);
        Say($"{count} changed on {lines} line(s)");
    }

    void ChangeOne(FindSpec f, Screen s, string dir)
    {
        if (dir is "" or "ALL") dir = f.Direction is "PREV" or "LAST" ? "PREV" : "NEXT";
        var (l, col) = From(s);
        if (_wrap) (l, col) = dir == "PREV" ? (_lines.Count - 1, int.MaxValue) : (0, 0);
        if (dir == "PREV" && _hit is { } h && h.Id == _curLine && h.Col == _curCol) col++;
        var hit = _lines.Count == 0 ? null : Search(f, dir, l, col, true);
        if (hit is null)
        {
            bool again = !_wrap && dir is "NEXT" or "PREV" && !_wrap && Search(f, dir == "NEXT" ? "FIRST" : "LAST", 0, 0, true) is not null;
            _wrap = again; _hit = null;
            Say(again ? (dir == "NEXT" ? "*Bottom of data reached*" : "*Top of data reached*") : $"No {f.Describe} found", !again);
            return;
        }
        _wrap = false; _hit = null;
        var (i, st, len) = hit.Value;
        string made = f.Replacement(_lines[i].Text.Substring(st, len));
        Update(i, Replace(f, _lines[i].Text, st, len), true); Reveal(i);
        Want(_lines[i].Id, dir is "PREV" or "LAST" ? st : st + made.Length);
        Say($"{f.Describe} changed");
    }

    void Exclude(string arg)
    {
        var f = FindSpec.Parse(arg, 1, _find);
        var (a, b) = LabelRange(f);
        if (!f.HasText && f.Direction != "ALL") throw new CommandError("EXCLUDE ALL or EXCLUDE string ALL");
        int n = 0;
        for (int i = a; i <= b; i++)
        {
            if (!InScope(i, f) || f.HasText && f.Hits(_lines[i].Text, _boundL, _boundR).Count == 0) continue;
            _lines[i] = _lines[i] with { Excluded = true }; n++;
            if (f.Direction != "ALL") break;
        }
        Say(n == 0 ? $"No {f.Describe} found" : $"{n} line(s) excluded", n == 0);
    }

    void DeleteLines(string arg)
    {
        var f = FindSpec.Parse(arg, 0, null);
        if (f.Direction != "ALL" && f.Label1 is null) throw new CommandError("DELETE ALL X, ALL NX, ALL or .a .b");
        var (a, b) = LabelRange(f);
        var gone = Enumerable.Range(a, Math.Max(0, b - a + 1)).Where(i => InScope(i, f)).ToList();
        for (int k = gone.Count - 1; k >= 0; k--) _lines.RemoveAt(gone[k]);
        if (gone.Count > 0) Touch();
        Say($"{gone.Count} line(s) deleted");
    }

    void Reset(string arg)
    {
        var a = arg.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool all = a.Length == 0;
        bool Is(params string[] n) => a.Any(x => n.Contains(x));
        if (a.Any(x => x is not ("X" or "EXCLUDED" or "EX" or "LABEL" or "LAB" or "CHANGE" or "CHG" or "ERROR" or "ERR" or "COMMAND" or "COM" or "SPECIAL" or "SPE" or "ALL"))) throw new CommandError("Invalid RESET operand");
        if (all || Is("COMMAND", "COM", "ALL")) _topPending = null;
        if (all || Is("SPECIAL", "SPE", "ALL")) _lines.RemoveAll(l => l.Kind != LineKind.Data);
        for (int i = 0; i < _lines.Count; i++)
        {
            var l = _lines[i];
            if (all || Is("ALL", "COMMAND", "COM")) l = l with { Pending = null };
            if (all || Is("ALL", "X", "EXCLUDED", "EX")) l = l with { Excluded = false };
            if (l.Flag is not null && (all || Is("ALL") || l.Flag == "==CHG>" && Is("CHANGE", "CHG") || l.Flag == "==ERR>" && Is("ERROR", "ERR"))) l = l with { Flag = null };
            if (Is("ALL", "LABEL", "LAB")) l = l with { Label = null };
            _lines[i] = l;
        }
        _blockState = null;
    }

    // ---- the rest ----

    void Sort(string arg)
    {
        bool desc = false; int c1 = 0, c2 = 0; bool? x = null; string? l1 = null, l2 = null;
        foreach (var t in arg.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (t is "A" or "D") desc = t == "D";
            else if (t == "X") x = true; else if (t == "NX") x = false;
            else if (t[0] == '.') { if (l1 is null) l1 = t; else l2 = t; }
            else if (int.TryParse(t, out int n) && n > 0) { if (c1 == 0) c1 = n; else c2 = n; }
            else throw new CommandError("SORT [col1 col2] [A|D] [X|NX] [.a .b]");
        }
        var scope = new FindSpec { Excluded = x, Label1 = l1, Label2 = l2 };
        var (a, b) = LabelRange(scope);
        var idx = Enumerable.Range(a, Math.Max(0, b - a + 1)).Where(i => InScope(i, scope)).ToList();
        string Key(Line l)
        {
            int from = Math.Max(0, c1 - 1);
            if (l.Text.Length <= from) return "";
            return c2 > 0 ? l.Text[from..Math.Min(l.Text.Length, Math.Max(from, c2))] : l.Text[from..];
        }
        var rows = idx.Select(i => _lines[i]).ToList();
        rows = (desc ? rows.OrderByDescending(Key, StringComparer.Ordinal) : rows.OrderBy(Key, StringComparer.Ordinal)).ToList();
        for (int k = 0; k < idx.Count; k++) _lines[idx[k]] = rows[k];
        Touch();
        Say($"{idx.Count} lines sorted");
    }

    void Expand(string arg)
    {
        int n = arg == "" ? 8 : int.TryParse(arg, out int k) && k is > 0 and <= 32 ? k : throw new CommandError("EXPAND 1 to 32");
        int[]? stops = _tabChars && arg == "" ? _stops : null;
        if (_tabChars) SetTabs(_tabs, false);      // bring the tab characters back first, so UNDO can restore them
        int count = 0;
        for (int i = 0; i < _lines.Count; i++)
        {
            if (_lines[i].Kind != LineKind.Data || !_lines[i].Text.Contains('\t')) continue;
            if (stops is not null) { Update(i, ExpandTabs(_lines[i].Text, stops).Text); count++; continue; }
            var sb = new System.Text.StringBuilder();
            foreach (char c in _lines[i].Text) if (c == '\t') sb.Append(' ', n - sb.Length % n); else sb.Append(c);
            Update(i, sb.ToString()); count++;
        }
        Say($"{count} line(s) expanded");
    }

    void Profile()
    {
        string On(bool b) => b ? "ON" : "OFF";
        var at = Math.Max(0, _top - 1);
        _lines.InsertRange(at,
        [
            new Line($"{_hilite.Name}  {_format.Name}  LINES {Data.Count()}  FINAL-EOL {On(_format.FinalEol)}", LineKind.Note),
            new Line($"CAPS {On(_capsOn)}  PRESERVE {On(_preserve)}  HILITE {On(_hiliteOn)}  BOUNDS {(_boundR == 0 ? "NONE" : $"{_boundL} {_boundR}")}  MASK {On(_mask != "")}  TABS {On(_stops.Length > 0)}{(_tabChars ? " X'09'" : "")}", LineKind.Note)
        ]);
        _blockState = null; if (_top == 0) _top = 1;
    }
}
