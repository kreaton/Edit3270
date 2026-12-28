namespace Edit3270.Core;

/// <summary>One open file: state, screen layout and the Enter/PF processing cycle.</summary>
public sealed partial class EditorSession : IPanel
{
    readonly Host _host;
    List<Line> _lines = [];
    FileFormat _format = new();
    Highlighter _hilite;
    bool[]? _blockState;

    public string? FilePath { get; private set; }
    public bool View { get; private set; }
    public bool IsHelp { get; private init; }
    public IPanel? ReturnTo { get; set; }
    bool _xedit;
    public bool Xedit
    {
        get => _xedit;
        set { if (_xedit == value) return; _xedit = value; if (value && _top == 0 && Data.Any()) _top = 1; _wantCommand = true; }
    }

    // View position. _top is "virtual": 0 = Top of Data, 1..n = lines, n+1 = Bottom of Data.
    // It is the first row shown in ISPF style and the current line in XEDIT style.
    int _top, _left;
    string _scroll = "CSR";
    bool _capsOn, _preserve, _hiliteOn = true, _numbers, _scale = true;
    int _boundL, _boundR;
    string _mask = "";                    // what new lines start with; a =MASK> line shows and edits it
    string _message = "";
    bool _alarm;

    // Where the cursor goes on the next render.
    bool _wantCommand = true;
    long _wantLine; int _wantCol; bool _wantPrefix;

    // Cursor position when the screen was sent (0 = not on a line).
    long _curLine; int _curCol; bool _curInData;

    // Undo
    sealed record Snap(List<Line> Lines, long State);
    readonly List<Snap> _undo = [], _redo = [];
    long _state, _saved, _stateSeq;

    public long State => _state;
    public bool Dirty => !View && _state != _saved;
    public string Message => _message;
    public IReadOnlyList<Line> Lines => _lines;
    public IEnumerable<Line> Data => _lines.Where(l => l.Kind == LineKind.Data);
    public string Text => string.Join("\n", Data.Select(l => l.Text));

    EditorSession(Host host, string? path)
    {
        _host = host; FilePath = path;
        _hilite = Highlighter.For(path ?? "", "");
    }

    public static EditorSession FromFile(Host host, string path, bool view = false)
    {
        var e = new EditorSession(host, path) { View = view };
        if (File.Exists(path)) (e._lines, e._format) = FileFormat.Load(path);
        else if (view) throw new CommandError("File not found");
        else e._message = "New file";
        e._hilite = Highlighter.For(path, e._lines.FirstOrDefault()?.Text ?? "");
        if (e._lines.Any(l => l.Text.Contains('\t'))) e._message = "File has tabs - see TABS and EXPAND";
        return e;
    }

    public static EditorSession FromText(Host host, string text, string? path = null)
    {
        var e = new EditorSession(host, path);
        if (text != "") e._lines = text.Split('\n').Select(t => new Line(t)).ToList();
        return e;
    }

    public static EditorSession Help(Host host) =>
        new(host, null) { View = true, IsHelp = true, _lines = HelpText.Text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Select(t => new Line(t)).ToList() };

    void Say(string m, bool alarm = false) { _message = m; _alarm = alarm; }
    void Touch() { _state = ++_stateSeq; _blockState = null; }
    int IndexOf(long id) => _lines.FindIndex(l => l.Id == id);
    void Want(long id, int col, bool prefix = false) { _wantLine = id; _wantCol = col; _wantPrefix = prefix; _wantCommand = false; }

    Line NewInsert() => new(_mask, LineKind.Insert);

    /// <summary>Cursor column on a new line: the first free place in the mask, or the given indent without one.</summary>
    int InsertColumn(int indent)
    {
        if (_mask == "") return indent;
        int c = _mask.Length - _mask.TrimStart().Length;
        while (c < _mask.Length && _mask[c] != ' ') c++;
        return c + 1 >= _mask.Length || _mask[c + 1] == ' ' ? c + 1 : c;     // leave a blank after the mask text
    }

    /// <summary>Shows the =MASK> line above the given list position. There is only one at a time.</summary>
    void ShowMask(int at) => ShowSetting(LineKind.Mask, at);

    void ShowSetting(LineKind kind, int at)
    {
        var line = new Line("", kind);
        _lines.Insert(at, line);
        _lines.RemoveAll(l => l.Kind == kind && l.Id != line.Id);
        _blockState = null;
        Want(line.Id, 0);
    }

    /// <summary>The text of a row; the mask and tabs lines show the current setting.</summary>
    string Shown(Line l) => l.Kind switch { LineKind.Mask => _mask, LineKind.Tabs => _tabs, _ => l.Text };

    void Update(int i, string text, bool flag = false)
    {
        if (_lines[i].Text == text) return;
        _lines[i] = _lines[i] with { Text = text, Flag = flag ? "==CHG>" : _lines[i].Flag };
        Touch();
    }

    // ---------------------------------------------------------------- layout

    enum RowKind { Top, Bottom, Line, Excluded }
    readonly record struct RowInfo(RowKind Kind, int Index, int Count);

    int Bottom => _lines.Count + 1;
    int GroupEnd(int i) { if (!_lines[i].Excluded) return i; while (i + 1 < _lines.Count && _lines[i + 1].Excluded) i++; return i; }
    int GroupStart(int i) { if (!_lines[i].Excluded) return i; while (i > 0 && _lines[i - 1].Excluded) i--; return i; }

    RowInfo At(int v)
    {
        if (v <= 0) return new(RowKind.Top, -1, 1);
        if (v >= Bottom) return new(RowKind.Bottom, _lines.Count, 1);
        int i = v - 1;
        if (!_lines[i].Excluded) return new(RowKind.Line, i, 1);
        int a = GroupStart(i), b = GroupEnd(i);
        return new(RowKind.Excluded, a, b - a + 1);
    }
    int Step(int v, int n)
    {
        for (; n > 0 && v < Bottom; n--) { var r = At(v); v = r.Kind == RowKind.Excluded ? r.Index + r.Count + 1 : v + 1; }
        for (; n < 0 && v > 0; n++) { v--; var r = At(v); if (r.Kind == RowKind.Excluded) v = r.Index + 1; }
        return Math.Clamp(v, 0, Bottom);
    }

    int KeyRows => _host.ShowKeys ? 2 : 0;
    int FirstRow => _xedit ? 2 : 4;
    int LastRow(Screen s) => _xedit ? s.Rows - 3 : s.Rows - 1 - KeyRows;
    int CurrentRow(Screen s) => _xedit ? (FirstRow + LastRow(s)) / 2 : FirstRow;
    int DataWidth(Screen s) => s.Cols - 8;

    /// <summary>Which virtual line each data row shows; -1 = blank, -2 = scale.</summary>
    Dictionary<int, int> RowMap(Screen s)
    {
        var map = new Dictionary<int, int>();
        int cur = CurrentRow(s);
        for (int r = cur, v = _top, done = 0; r <= LastRow(s); r++)
        {
            if (_xedit && _scale && r == cur + 1) { map[r] = -2; continue; }
            map[r] = done == 1 ? -1 : v;
            if (v >= Bottom) done = 1; else v = Step(v, 1);
        }
        for (int r = cur - 1, v = _top; r >= FirstRow; r--)
        {
            if (v <= 0) { map[r] = -1; continue; }
            v = Step(v, -1); map[r] = v;
        }
        return map;
    }

    static string Scale(int left, int w, bool xedit)
    {
        var a = new char[w];
        for (int i = 0; i < w; i++)
        {
            int c = left + i + 1;
            a[i] = c % 10 == 0 ? (char)('0' + c / 10 % 10) : c % 5 == 0 ? '+' : xedit ? '.' : '-';
        }
        return new string(a);
    }

    void EnsureVisible(Screen s, long id)
    {
        int i = IndexOf(id);
        if (i < 0) return;
        i = GroupStart(i);
        if (!RowMap(s).Values.Any(v => v > 0 && At(v).Index == i))
            _top = _xedit ? i + 1 : Math.Max(0, Step(i + 1, -((LastRow(s) - FirstRow) / 3)));
    }

    public void Render(Screen s)
    {
        if (!Data.Any() && !View && !_lines.Any(l => l.Kind == LineKind.Insert))
        {   // an empty file offers insert lines, like a new member
            for (int i = LastRow(s) - FirstRow - 1; i > 0; i--) _lines.Add(NewInsert());
            _top = 0;
            if (_message != "" || !_wantCommand) Want(_lines[^(LastRow(s) - FirstRow - 1)].Id, InsertColumn(0));
        }
        int w = DataWidth(s);
        if (_wantLine != 0)
        {
            EnsureVisible(s, _wantLine);
            if (!_wantPrefix)
            {
                if (_wantCol < _left) _left = Math.Max(0, _wantCol - w / 4);
                else if (_wantCol >= _left + w) _left = _wantCol - w + w / 4;
            }
        }
        _top = Math.Clamp(_top, 0, Bottom);
        if (_top > 0 && _top < Bottom) _top = At(_top) is { Kind: RowKind.Excluded } g ? g.Index + 1 : _top;

        if (_xedit) RenderXeditFrame(s); else RenderIspfFrame(s);
        _blockState ??= _hilite.BlockState(_lines);
        int number = 0, counted = -1;
        foreach (var (r, v) in RowMap(s).OrderBy(x => x.Key))
        {
            if (v == -1) continue;
            if (v == -2) { s.Put(r, 7, "|" + Scale(_left, w, true)[1..], Hue.White); continue; }
            var info = At(v);
            if (info.Kind is RowKind.Line)
            {
                for (; counted < info.Index; ) if (_lines[++counted].Kind == LineKind.Data) number++;
            }
            RenderRow(s, r, info, number, w);
        }
        s.TabStops.AddRange(_stops.Select(c => 8 + c - _left).Where(c => c >= 8 && c < s.Cols));
        PlaceCursor(s);
        _message = ""; _alarm = false;
    }

    void RenderRow(Screen s, int r, RowInfo info, int number, int w)
    {
        bool current = _xedit && r == CurrentRow(s);
        if (info.Kind is RowKind.Top or RowKind.Bottom)
        {
            string t = info.Kind == RowKind.Top ? (_xedit ? "* * * Top of File * * *" : " Top of Data ") : (_xedit ? "* * * End of File * * *" : " Bottom of Data ");
            if (info.Kind == RowKind.Top && !View)
                s.AddField(FieldKind.Prefix, r, 1, _xedit ? 5 : 6, _topPending ?? (_xedit ? "=====" : "******"), _topPending is null ? Hue.Blue : Hue.Red, -1);
            else s.Put(r, 1, _xedit ? "=====" : "******", Hue.Blue);
            if (_xedit) { s.Put(r, 8, t, current ? Hue.White : Hue.Blue); return; }
            int side = (w - t.Length) / 2;
            s.Put(r, 8, new string('*', side) + t + new string('*', w - side - t.Length), Hue.Blue);
            return;
        }
        var l = _lines[info.Index];
        string prefix = l.Pending ?? l.Label ?? l.Flag ?? (l.Kind switch
        {
            LineKind.Insert => "''''''", LineKind.Cols => "=COLS>", LineKind.Note => "=NOTE=", LineKind.Mask => _xedit ? "=MASK" : "=MASK>", LineKind.Tabs => _xedit ? "=TABS" : "=TABS>",
            _ => info.Kind == RowKind.Excluded ? "- - - " : _xedit && !_numbers ? "=====" : number.ToString("D6")[^6..]
        });
        if (_xedit && l.Pending is null && l.Label is null && l.Kind is not (LineKind.Mask or LineKind.Tabs)) prefix = l.Flag is not null || l.Kind != LineKind.Data || info.Kind == RowKind.Excluded ? "=====" : prefix.Length > 5 ? prefix[^5..] : prefix;
        Hue hue = l.Pending is not null ? Hue.Red : l.Label is not null ? Hue.Yellow : l.Flag == "==ERR>" ? Hue.Red : l.Flag is not null ? Hue.Yellow
            : l.Kind == LineKind.Insert ? Hue.Red : l.Kind != LineKind.Data ? Hue.White : _xedit ? Hue.Turquoise : Hue.Turquoise;
        if (View) s.Put(r, 1, prefix, hue);
        else s.AddField(FieldKind.Prefix, r, 1, _xedit ? 5 : 6, prefix, hue, info.Index);
        if (info.Kind == RowKind.Excluded)
        {
            string x = $"  {info.Count} Line(s) not Displayed";
            string dashes = string.Concat(Enumerable.Repeat("- ", s.Cols))[..Math.Max(0, w - x.Length - 1)];
            s.Put(r, 8, _xedit ? $"-------------------- {info.Count} line(s) not displayed --------------------" : dashes + x, Hue.Blue);
            return;
        }
        if (l.Kind == LineKind.Cols) { s.Put(r, 8, Scale(_left, w, false), Hue.White); return; }
        if (l.Kind == LineKind.Note) { s.Put(r, 8, l.Text, Hue.White); return; }
        string text = Shown(l);
        string seg = text.Length > _left ? text.Substring(_left, Math.Min(w, text.Length - _left)) : "";
        Hue[]? paint = _hiliteOn && l.Kind == LineKind.Data ? _hilite.Paint(l.Text, _blockState![info.Index]) : null;
        if (IsHelp && l.Text.Length > 0 && l.Text[0] != ' ') paint = Enumerable.Repeat(Hue.White, l.Text.Length).ToArray();
        if (View) s.Put(r, 8, seg, Hue.Green);
        else s.AddField(FieldKind.Data, r, 8, w, seg, Hue.Green, info.Index);
        for (int c = 0; c < w; c++)
        {
            ref var cell = ref s.At(r, 8 + c);
            cell.Color = paint is not null && c + _left < paint.Length ? paint[c + _left] : Hue.Green;
            if (current && (cell.Color == Hue.Green)) cell.Color = Hue.White;
        }
    }

    const string Menu = "Files  Save  Undo  Redo  Reset  Swap  Profile  XEDIT  Help";

    void RenderIspfFrame(Screen s)
    {
        s.Put(0, 1, Menu, Hue.White);
        s.Put(1, 0, new string('─', s.Cols), Hue.Blue);
        string name = IsHelp ? "3270 EDIT TUTORIAL" : FilePath ?? "(untitled)";
        string right = $"Columns {_left + 1:D5} {_left + DataWidth(s):D5}";
        if (_message != "")
        {
            if (_message.Length <= s.Cols / 2) right = _message;
            else { s.Put(1, 0, (" " + _message).PadRight(s.Cols), _alarm ? Hue.Red : Hue.Yellow); }
        }
        string title = (View ? "VIEW" : "EDIT") + "       ";
        int room = s.Cols - title.Length - right.Length - 5;
        if (name.Length > room) name = "..." + name[^Math.Max(1, room - 3)..];
        s.Put(2, 1, title + name + (Dirty ? " *" : ""), Hue.White);
        s.Put(2, s.Cols - right.Length - 1, right, right == _message ? (_alarm ? Hue.Red : Hue.Yellow) : Hue.Blue);
        s.Put(3, 1, "Command ===>", Hue.Green);
        s.AddField(FieldKind.Command, 3, 14, s.Cols - 14 - 18, _keepCommand ?? "", Hue.Turquoise);
        s.Put(3, s.Cols - 17, "Scroll ===>", Hue.Green);
        s.AddField(FieldKind.Scroll, 3, s.Cols - 5, 4, _scroll, Hue.Turquoise);
        _keepCommand = null;
        RenderKeys(s);
    }

    KeyMap Keys => _xedit ? _host.XeditKeys : _host.IspfKeys;

    /// <summary>The bottom rows with what F1 to F12 do now. Uses only protected cells, so it may run at any time.</summary>
    public void RenderKeys(Screen s)
    {
        if (!_host.ShowKeys) return;
        int add = _host.PfShift == PfShift.Off ? 0 : 12;
        if (_xedit) { RenderXeditKeys(s, add); return; }
        for (int n = 1; n <= 12; n++)
            s.Put(s.Rows - (n <= 6 ? 2 : 1), 1 + (n - 1) % 6 * 13, $"{"F" + (n + add),3}={Keys.Label(n + add)}".PadRight(13), Hue.Blue);
    }

    void PlaceCursor(Screen s)
    {
        if (_wantLine != 0)
        {
            int i = IndexOf(_wantLine);
            int at = i < 0 ? -1 : GroupStart(i);
            var f = s.Fields.FirstOrDefault(f => f.Tag == at && at >= 0 && f.Kind == (_wantPrefix ? FieldKind.Prefix : FieldKind.Data))
                 ?? s.Fields.FirstOrDefault(f => f.Tag == at && at >= 0 && f.Kind == FieldKind.Prefix);
            if (f is not null) { s.Row = f.Row; s.Col = f.Kind == FieldKind.Data ? Math.Min(8 + _wantCol - _left, s.Cols - 1) : f.Col; }
            else if (View && at >= 0)
                foreach (var (r, v) in RowMap(s)) if (v > 0 && At(v).Index == at) { s.Row = r; s.Col = Math.Clamp(8 + _wantCol - _left, 8, s.Cols - 1); }
        }
        else if (_wantCommand) s.Home();
        _wantCommand = false; _wantLine = 0;
    }

    // ---------------------------------------------------------------- processing

    readonly List<string> _history = [];
    int _recall;
    string? _keepCommand;

    public void Process(Screen s, Aid aid) => Process(s, aid, null);

    public void Process(Screen s, Aid aid, string? forced)
    {
        var before = new Snap([.. _lines], _state);
        _before = before;
        Say("");
        ReadCursor(s);
        string key = forced ?? (aid == Aid.Enter ? "" : Keys[(int)aid]);
        var cf = s.Fields.FirstOrDefault(f => f.Kind == FieldKind.Command);
        string typed = cf is null ? "" : s.Read(cf).Trim();
        string command = aid == Aid.Enter && forced is null ? typed : key;
        if (command != typed) _keepCommand = typed;
        _isUndo = false; _forced = forced is not null;
        try
        {
            ReadScroll(s);
            Commit(s, aid == Aid.Enter && forced is null);
            if (aid != Aid.Enter && KeyMap.IsLineCommand(key)) { PutOnCursorLine(key[1..], s); command = ""; }
            if (command is "UP" or "DOWN" or "LEFT" or "RIGHT" or "BACKWARD" or "FORWARD" && typed != "" && (typed.ToUpperInvariant() is "M" or "MAX" or "P" or "PAGE" or "H" or "HALF" or "CSR" || int.TryParse(typed, out _)))
            { command += " " + typed; _keepCommand = null; }
            var verb = command.Split(' ')[0].ToUpperInvariant();
            bool lineCommandsOk = !View && LineCommands(verb, s);
            if (View) lineCommandsOk = true;
            if (command != "" && (lineCommandsOk || verb is "RESET" or "RES" or "CANCEL" or "CAN" or "QQUIT" or "HELP" or "UNDO" or "REDO"))
            {
                if (aid == Aid.Enter && forced is null && verb is not ("?" or "=" or "RETRIEVE")) { _history.Remove(command); _history.Add(command); _recall = _history.Count; }
                Execute(command, s);
            }
            else if (command != "" && command == typed) _keepCommand = typed;
        }
        catch (CommandError e) { Say(e.Message, true); if (command == typed) { _keepCommand = typed; } }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Say("I/O error: " + e.Message, true); }
        _source = null; _dest = null;
        AlignTabs();
        if (command == typed && typed != "" && _wantLine == 0) _wantCommand = true;
        if (_state != before.State && !_isUndo)
        {
            _undo.Add(before);
            if (_undo.Count > 200) _undo.RemoveAt(0);
            _redo.Clear();
        }
    }
    bool _isUndo, _forced;

    void Undo(bool redo)
    {
        var (from, to) = redo ? (_redo, _undo) : (_undo, _redo);
        if (from.Count == 0) throw new CommandError(redo ? "Nothing to redo" : "Nothing to undo");
        var snap = from[^1]; from.RemoveAt(from.Count - 1);
        to.Add(new Snap([.. _lines], _state));
        _topPending = null;   // half-typed line commands do not come back
        _lines = snap.Lines.Select(l => l.Pending is null ? l : l with { Pending = null }).ToList(); _state = snap.State; _blockState = null; _isUndo = true;
        Say(redo ? "Change redone" : "Change undone");
    }

    /// <summary>A function key with a line command: the same as typing it over the number of the line with the cursor.</summary>
    void PutOnCursorLine(string command, Screen s)
    {
        NeedEdit();
        if (RowMap(s).TryGetValue(s.Row, out int v) && v == 0) { _topPending = command; return; }
        int i = _curLine == 0 ? -1 : IndexOf(_curLine);
        if (i < 0) throw new CommandError("Put the cursor on a line");
        if (_lines[i].Kind == LineKind.Insert) Touch();      // as when Enter is pressed: it is a real line now
        _lines[i] = _lines[i] with { Pending = command, Kind = _lines[i].Kind == LineKind.Insert ? LineKind.Data : _lines[i].Kind };
    }

    void ReadCursor(Screen s)
    {
        _curLine = 0; _curCol = 0; _curInData = false;
        if (RowMap(s).TryGetValue(s.Row, out int v) && v > 0 && v < Bottom)
        {
            var info = At(v);
            _curLine = _lines[info.Index].Id;
            _curInData = s.Col >= 8 && info.Kind == RowKind.Line;
            _curCol = _left + Math.Max(0, s.Col - 8);
        }
    }

    void ReadScroll(Screen s)
    {
        var f = s.Fields.FirstOrDefault(f => f.Kind == FieldKind.Scroll);
        if (f is null) return;
        var t = s.Read(f).Trim().ToUpperInvariant();
        t = t switch { "P" or "PAG" => "PAGE", "H" or "HAL" => "HALF", "C" or "CS" => "CSR", "M" => "MAX", "D" or "DAT" => "DATA", _ => t };
        if (t is "PAGE" or "HALF" or "CSR" or "MAX" or "DATA" || (int.TryParse(t, out int n) && n > 0)) _scroll = t;
        else throw new CommandError("Scroll: PAGE, HALF, CSR, MAX, DATA or a number");
    }

    /// <summary>Moves everything the user typed from the screen into the file.</summary>
    void Commit(Screen s, bool enter)
    {
        int w = DataWidth(s);
        long follow = 0;
        string? tabs = null;
        foreach (var f in s.Fields.Where(f => f.Modified).ToList())
        {
            if (f.Kind == FieldKind.Data)
            {
                var l = _lines[f.Tag];
                string typed = s.Read(f);
                if (_capsOn) typed = typed.ToUpperInvariant();
                string old = Shown(l);
                string text = old.Length <= _left && typed == "" ? old : old.PadRight(_left)[.._left] + typed;
                if (old.Length > _left + w) text = text.PadRight(_left + w) + old[(_left + w)..];
                if (!_preserve && old.Length <= _left + w) text = text.TrimEnd(' ');
                if (l.Kind == LineKind.Mask) _mask = text;      // not part of the file, so not a change to it
                else if (l.Kind == LineKind.Tabs) tabs = text;
                else if (l.Kind == LineKind.Insert)
                {
                    _lines[f.Tag] = l with { Kind = LineKind.Data, Text = text };
                    Touch();
                    if (_curLine == l.Id) follow = l.Id;
                }
                else Update(f.Tag, text);
            }
            else if (f.Kind == FieldKind.Prefix)
            {
                bool wasText = f.Tag < 0 ? _topPending is not null : _lines[f.Tag].Pending is not null || _lines[f.Tag].Label is not null;
                string cmd = (wasText ? s.Read(f).Trim() : s.ReadTouched(f)).ToUpperInvariant();
                if (f.Tag < 0) _topPending = cmd == "" ? null : cmd;
                else _lines[f.Tag] = cmd.StartsWith('.')
                    ? _lines[f.Tag] with { Label = cmd, Pending = null }
                    : _lines[f.Tag] with { Pending = cmd == "" ? null : cmd, Label = wasText && cmd == "" ? null : _lines[f.Tag].Label };
            }
        }
        if (tabs is not null) SetTabs(tabs, _tabChars);
        // a label belongs to one line only
        foreach (var g in s.Fields.Where(f => f is { Kind: FieldKind.Prefix, Modified: true, Tag: >= 0 }).Select(f => _lines[f.Tag]).Where(l => l.Label is not null).ToList())
            for (int i = 0; i < _lines.Count; i++) if (_lines[i].Label == g.Label && _lines[i].Id != g.Id) _lines[i] = _lines[i] with { Label = null };

        if (!enter) return;
        for (int i = 0; i < _lines.Count; i++)      // an insert line given a line command is a real line
            if (_lines[i] is { Kind: LineKind.Insert, Pending: not null }) { _lines[i] = _lines[i] with { Kind = LineKind.Data }; Touch(); }
        if (follow != 0)
        {
            int i = IndexOf(follow);
            int indent = InsertColumn(_lines[i].Text.Length - _lines[i].Text.TrimStart().Length);
            if (i + 1 < _lines.Count && _lines[i + 1].Kind == LineKind.Insert) Want(_lines[i + 1].Id, indent);
            else { var n = NewInsert(); _lines.Insert(i + 1, n); Want(n.Id, indent); }
        }
        long keep = _wantLine;
        int first = _top - 1;
        for (int i = _lines.Count - 1; i >= 0; i--)
            if (_lines[i].Kind == LineKind.Insert && _lines[i].Id != keep) { _lines.RemoveAt(i); if (i < first) _top--; }
        _blockState = null;
    }

    /// <summary>Ctrl+V: multi-line text goes in at the cursor, or into the field for other fields.</summary>
    public void PasteAtCursor(Screen s, string text)
    {
        var parts = text.ReplaceLineEndings("\n").Split('\n');
        if (View || s.Current is not { Kind: FieldKind.Data }) { s.TypeText(parts[0]); return; }
        var before = new Snap([.. _lines], _state);
        Say("");
        ReadCursor(s);
        if (_curLine != 0 && _lines[IndexOf(_curLine)].Kind is LineKind.Mask or LineKind.Tabs) { s.TypeText(parts[0]); return; }
        Commit(s, false);
        _keepCommand = s.Fields.Where(f => f.Kind == FieldKind.Command).Select(s.Read).FirstOrDefault();
        int i = IndexOf(_curLine);
        var l = _lines[i].Text.PadRight(_curCol);
        string head = l[.._curCol], tail = l[_curCol..];
        var made = parts.Select((p, k) => (k == 0 ? head : "") + p + (k == parts.Length - 1 ? tail : "")).ToList();
        _lines[i] = _lines[i] with { Text = made[0], Kind = LineKind.Data };
        var extra = made.Skip(1).Select(t => new Line(t)).ToList();
        _lines.InsertRange(i + 1, extra);
        Touch(); AlignTabs();
        Want(extra.Count == 0 ? _lines[i].Id : extra[^1].Id, extra.Count == 0 ? _curCol + parts[0].Length : parts[^1].Length);
        _undo.Add(before); _redo.Clear();
    }
}
