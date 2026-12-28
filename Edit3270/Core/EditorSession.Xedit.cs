using System.Text.RegularExpressions;
namespace Edit3270.Core;

/// <summary>XEDIT command set. Commands act from the current line (the highlighted middle row).</summary>
public sealed partial class EditorSession
{
    string _lastXedit = "";

    // name, shortest abbreviation
    static readonly (string Name, int Min)[] XeditNames =
    [
        ("ADD", 1), ("ALL", 3), ("BACKWARD", 2), ("BOTTOM", 1), ("CHANGE", 1), ("CURSOR", 3), ("CASE", 4), ("CMSG", 4), ("DELETE", 3), ("DOWN", 1), ("DUPLICATE", 3),
        ("FILE", 4), ("FFILE", 2), ("FORWARD", 2), ("GET", 3), ("HELP", 1), ("INPUT", 1), ("ISPF", 4), ("LOCATE", 1), ("LOWERCASE", 3), ("LINEADD", 7), ("LEFT", 2), ("NEXT", 1),
        ("NUMBER", 3), ("PUT", 3), ("PUTD", 4), ("QUIT", 4), ("QQUIT", 2), ("REPLACE", 1), ("RIGHT", 2), ("RGTLEFT", 7), ("SAVE", 4), ("SSAVE", 2), ("SCALE", 4), ("SPLTJOIN", 8), ("TABKEY", 6),
        ("TOP", 3), ("UP", 1), ("UPPERCASE", 3), ("XEDIT", 1)
    ];

    [GeneratedRegex(@"^([A-Za-z]+|[?=]|)\s*(.*)$", RegexOptions.Singleline)]
    private static partial Regex Verb();

    void XeditHeader(Screen s)
    {
        string name = Path.GetFileNameWithoutExtension(FilePath ?? (IsHelp ? "HELP" : "UNTITLED")).ToUpperInvariant(), ext = Path.GetExtension(FilePath ?? "").TrimStart('.').ToUpperInvariant();
        int longest = _lines.Count == 0 ? 0 : _lines.Max(l => l.Text.Length);
        int line = _top <= 0 ? 0 : _lines.Take(Math.Min(_top, _lines.Count)).Count(l => l.Kind == LineKind.Data);
        string right = $"V {longest}  Size={Data.Count()} Line={line} Col={_left + 1} Alt={(Dirty ? _undo.Count : 0)}";
        int room = s.Cols - right.Length - 4;
        string left = $"{name.PadRight(8)} {ext.PadRight(8)} A1";
        if (left.Length > room) left = left[..room];
        s.Put(0, 1, left, Hue.White); s.Put(0, s.Cols - right.Length - 1, right, Hue.White);
    }

    void RenderXeditFrame(Screen s)
    {
        XeditHeader(s);
        if (_message != "") s.Put(1, 1, _message, _alarm ? Hue.Red : Hue.Yellow);
        s.Put(s.Rows - 2, 0, "====>", Hue.Green);
        s.AddField(FieldKind.Command, s.Rows - 2, 6, s.Cols - 7, _keepCommand ?? "", Hue.Turquoise);
        _keepCommand = null;
        int n = _host.Ring.Count;
        string foot = $"X E D I T  {n} File{(n == 1 ? "" : "s")}";
        s.Put(s.Rows - 1, s.Cols - foot.Length - 1, foot, Hue.Blue);
        RenderKeys(s);
    }

    /// <summary>One row, shared with the number of files. The user's own keys come first when there is no room for all.</summary>
    void RenderXeditKeys(Screen s, int add)
    {
        int room = s.Cols - $"X E D I T  {_host.Ring.Count} Files".Length - 4, used = 0;
        var shown = new SortedDictionary<int, string>();
        foreach (int n in Enumerable.Range(1 + add, 12).Where(n => Keys.IsOwn(n) || (n - add) is not (4 or 9 or 10 or 12)).OrderByDescending(Keys.IsOwn))
        {
            string t = $"{n}={Keys.Label(n)} ";
            if (used + t.Length > room + 1) continue;
            shown[n] = t; used += t.Length;
        }
        s.Put(s.Rows - 1, 1, string.Concat(shown.Values).PadRight(room), Hue.Blue);
    }

    void ExecuteXedit(string command, Screen s)
    {
        if (command is "=") { if (_lastXedit == "") throw new CommandError("No command to repeat"); command = _lastXedit; }
        else if (!_forced && command is not ("?" or "TABKEY" or "CURSOR" or "RFIND" or "RCHANGE" or "BACKWARD" or "FORWARD" or "RGTLEFT" or "LINEADD" or "SPLTJOIN" or "QUIT" or "HELP")) _lastXedit = command;

        if (command[0] is '/' or ':' or '+' or '-' or '.' or '*' || char.IsDigit(command[0])) { LocateX(command); return; }
        if (command.StartsWith("SET ", StringComparison.OrdinalIgnoreCase)) command = command[4..].TrimStart();
        var m = Verb().Match(command);
        string word = m.Groups[1].Value.ToUpperInvariant(), arg = m.Groups[2].Value;
        if (word != "QQUIT") _confirmCancel = false;
        if (word is not ("SAVE" or "FILE")) _confirmSave = false;
        string verb = XeditNames.FirstOrDefault(n => word.Length >= n.Min && n.Name.StartsWith(word)).Name ?? word;
        if (verb == "SAVE" || verb == "SSAVE") { if (verb == "SSAVE") _confirmSave = true; Save(arg.Trim()); return; }

        switch (verb)
        {
            case "LOCATE": LocateX(arg); return;
            case "NEXT" or "DOWN": MoveCurrent(Count(arg)); return;
            case "UP": MoveCurrent(-Count(arg)); return;
            case "TOP": _top = 0; return;
            case "BOTTOM": _top = _lines.Count; return;
            case "BACKWARD" or "FORWARD":
                int rows = LastRow(s) - FirstRow;
                if (arg.Trim() is "*" or "M" or "MAX") _top = verb == "BACKWARD" ? 0 : _lines.Count;
                else MoveCurrent((verb == "BACKWARD" ? -1 : 1) * rows * Count(arg));
                return;
            case "RIGHT" or "LEFT": _left = Math.Max(0, _left + (verb == "RIGHT" ? 1 : -1) * Count(arg)); return;
            case "RGTLEFT": _left = _left == 0 ? DataWidth(s) * 3 / 4 : 0; return;
            case "CHANGE": NeedEdit(); ChangeX(arg); return;
            case "ALL": AllX(arg.Trim()); return;
            case "FILE" or "FFILE": NeedEdit(); if (verb == "FFILE") _confirmSave = true; if (Save(arg.Trim())) { _host.Close(this); } else _keepCommand = command; return;
            case "QUIT": if (Dirty) throw new CommandError("File has been changed; type QQUIT to quit anyway"); _host.Close(this); return;
            case "QQUIT": _host.Close(this); return;
            case "XEDIT": if (arg.Trim() == "") _host.Swap(); else _host.Open(Relative(arg)).Xedit = true; return;
            case "ISPF": Xedit = false; _wantCommand = true; return;
            case "HELP": _host.ShowHelp(); return;
            case "NUMBER": _numbers = OnOff(arg.Trim(), _numbers); return;
            case "SCALE": _scale = OnOff(arg.Trim(), _scale); return;
            case "TABKEY": s.Tab(); return;
            case "CURSOR": _wantCommand = true; return;
        }
        if (Common(verb, arg.Trim(), s)) return;
        NeedEdit();
        switch (verb)
        {
            case "INPUT":
                if (arg == "") { InsertAfterCurrent(LastRow(s) - CurrentRow(s) - 1); return; }
                var add = new Line(arg); _lines.Insert(Math.Clamp(_top, 0, _lines.Count), add); Touch(); _top = IndexOf(add.Id) + 1; return;
            case "ADD": InsertAfterCurrent(Count(arg)); return;
            case "LINEADD":
                if (_curLine == 0) { InsertAfterCurrent(1); return; }
                var ins = NewInsert(); _lines.Insert(IndexOf(_curLine) + 1, ins); _blockState = null; Want(ins.Id, InsertColumn(0)); return;
            case "REPLACE": Update(Current(), arg); return;
            case "DUPLICATE":
                int c = Current(); _lines.InsertRange(c + 1, Copies([_lines[c]], Math.Clamp(Count(arg), 1, 10000))); Touch(); return;
            case "DELETE":
                var (a, b) = Target(arg); int gone = b - a + 1; _lines.RemoveRange(a, gone); Touch(); _top = Math.Min(a + 1, Bottom); Say($"{gone} line(s) deleted"); return;
            case "UPPERCASE" or "LOWERCASE":
                var (u, v) = Target(arg);
                for (int i = u; i <= v; i++) if (_lines[i].Kind == LineKind.Data) Update(i, verb[0] == 'U' ? _lines[i].Text.ToUpperInvariant() : _lines[i].Text.ToLowerInvariant());
                return;
            case "GET": CopyFile(arg); return;
            case "PUT" or "PUTD":
                var w = arg.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                var (pa, pb) = Target(w.FirstOrDefault() ?? "");
                if (_source is null) _source = (new Op(verb == "PUTD" ? "M" : "C", 1, false, _lines[pa].Id, _lines[pb].Id), _lines.GetRange(pa, pb - pa + 1));
                if (w.Length > 1) Create(w[1], false); else Cut("");
                return;
            case "SPLTJOIN":
                if (!_curInData) throw new CommandError("Put the cursor in the text");
                int j = IndexOf(_curLine);
                if (_lines[j].Kind != LineKind.Data) throw new CommandError("Not a line of the file");
                if (_curCol < _lines[j].Text.Length) { SplitLine(j); return; }
                if (j + 1 >= _lines.Count) throw new CommandError("Nothing to join");
                string t = _lines[j].Text.PadRight(_curCol) + _lines[j + 1].Text.TrimStart();
                _lines.RemoveAt(j + 1); Update(j, t); Touch(); Want(_curLine, _curCol); return;
        }
        throw new CommandError($"Unknown command: {word}");
    }

    static int Count(string arg) => arg.Trim() switch { "" => 1, "*" => 1_000_000, var x when int.TryParse(x, out int n) && n >= 0 => Math.Min(n, 1_000_000), _ => throw new CommandError($"Invalid operand: {arg}") };

    void MoveCurrent(int n)
    {
        _top = Step(_top, n);
        if (_top >= Bottom) Say("End of file"); else if (_top == 0) Say("Top of file");
    }

    int Current() => _top >= 1 && _top <= _lines.Count ? _top - 1 : throw new CommandError("No line is current");

    void InsertAfterCurrent(int n)
    {
        var fresh = Enumerable.Range(0, Math.Clamp(n, 1, 1000)).Select(_ => NewInsert()).ToList();
        _lines.InsertRange(Math.Clamp(_top, 0, _lines.Count), fresh); _blockState = null;
        Want(fresh[0].Id, InsertColumn(0));
    }

    static (string Str, string Tail) Delimited(string a)
    {
        a = a.TrimStart();
        if (a == "" || char.IsLetterOrDigit(a[0])) throw new CommandError("Use delimiters, as in /string/");
        int e = a.IndexOf(a[0], 1);
        return e < 0 ? (a[1..], "") : (a[1..e], a[(e + 1)..]);
    }

    /// <summary>Resolves a target to a list index (-1 = top of file, Count = end of file).</summary>
    int Resolve(string t)
    {
        t = t.Trim();
        if (t == "*") return _lines.Count;
        if (t == "-*") return -1;
        int cur = _top - 1;
        if (t[0] == ':') return int.TryParse(t[1..], out int n) ? Nth(n) : throw new CommandError($"Invalid target: {t}");
        if (t[0] == '.') return LabelIndex(t);
        if (int.TryParse(t, out int k)) return Math.Clamp(Step(_top, k) - 1, -1, _lines.Count);
        int dir = 1;
        if (t[0] is '+' or '-') { if (t[0] == '-') dir = -1; t = t[1..]; }
        var (str, _) = Delimited(t);
        if (str == "") throw new CommandError("Search string is empty");
        var f = new FindSpec { Text = str, HasText = true };
        _find = f;
        for (int i = cur + dir; i >= 0 && i < _lines.Count; i += dir)
            if (InScope(i, f) && !_lines[i].Excluded && f.Hits(_lines[i].Text, _boundL, _boundR).Count > 0) return i;
        throw new CommandError("Target not found");
    }

    void LocateX(string t)
    {
        if (t.Trim() == "") { if (_find is null) throw new CommandError("Missing target"); t = "/" + _find.Text + "/"; if (_find.Text.Contains('/')) t = "\x01" + _find.Text + "\x01"; }
        _top = Resolve(t) + 1;
    }

    /// <summary>Range from the current line up to, but not including, the target.</summary>
    (int A, int B) Target(string t)
    {
        int cur = Current();
        t = t.Trim();
        if (t == "") return (cur, cur);
        if (t.Length > 0 && int.TryParse(t, out int n) && t[0] != '+')
        {
            if (n == 0) throw new CommandError("Invalid target: 0");
            if (n > 0) return (cur, Math.Min(GroupEnd(Math.Clamp(Step(_top, n - 1) - 1, 0, _lines.Count - 1)), _lines.Count - 1));
        }
        int to = Resolve(t);
        return to > cur ? (cur, to - 1) : to < cur ? (to + 1, cur) : (cur, cur);
    }

    void ChangeX(string arg)
    {
        arg = arg.TrimStart();
        var (from, rest) = Delimited(arg);
        string to, tail;
        int e = rest.IndexOf(arg[0]);
        (to, tail) = e < 0 ? (rest, "") : (rest[..e], rest[(e + 1)..]);
        if (from == "") throw new CommandError("Search string is empty");
        var f = new FindSpec { Text = from, HasText = true, To = to, HasTo = true, Type = 'C' };
        tail = tail.Trim();
        int per = 1;
        // the last word is the count per line unless the target itself is a /string/ with blanks
        var parts = Regex.Match(tail, @"^(\S.*?)(?:\s+(\*|\d+))?$");
        string target = parts.Success ? parts.Groups[1].Value : "";
        if (parts.Success && parts.Groups[2].Success) per = parts.Groups[2].Value == "*" ? int.MaxValue : int.Parse(parts.Groups[2].Value);
        if (_top == 0 && target is "*") _top = 1;
        var (a, b) = Target(target);
        _change = f; _find = f;
        ChangeRange(f, a, b, per);
    }

    void AllX(string arg)
    {
        if (arg == "") { for (int i = 0; i < _lines.Count; i++) Reveal(i); return; }
        var (str, _) = Delimited(arg);
        var f = new FindSpec { Text = str, HasText = true };
        if (str == "") throw new CommandError("Search string is empty");
        int n = 0, first = -1;
        var hits = _lines.Select(l => l.Kind == LineKind.Data && f.Hits(l.Text).Count > 0).ToList();
        if (!hits.Contains(true)) throw new CommandError("Target not found");
        for (int i = 0; i < _lines.Count; i++) { _lines[i] = _lines[i] with { Excluded = !hits[i] }; if (hits[i]) { n++; if (first < 0) first = i; } }
        _find = f; _top = first + 1;
        Say($"{n} line(s) selected - ALL shows everything again");
    }
}
