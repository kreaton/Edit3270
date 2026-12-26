using System.Text.RegularExpressions;
namespace Edit3270.Core;

/// <summary>Line (prefix-area) commands.</summary>
public sealed partial class EditorSession
{
    string? _topPending;
    sealed record Op(string Name, int N, bool HasN, long Start, long End);   // ids; Start 0 = Top of Data
    (Op Op, List<Line> Lines)? _source;   // C/M block claimed by CUT, CREATE, REPLACE
    Op? _dest;                            // A/B claimed by PASTE, COPY

    [GeneratedRegex(@"^(?:([A-Z]+|[/""<>()]+)(\d{0,5}|\*)|(\d{1,5})([A-Z]+|[""<>()]+))$")]
    private static partial Regex LineCmd();

    static readonly Dictionary<string, string> Blocks = new()
    { ["DD"] = "D", ["CC"] = "C", ["MM"] = "M", ["RR"] = "R", ["XX"] = "X", ["OO"] = "O", ["UCC"] = "UC", ["LCC"] = "LC", ["(("] = "(", ["))"] = ")", ["<<"] = "<", [">>"] = ">" };
    static readonly HashSet<string> Singles = ["I", "D", "C", "M", "R", "X", "O", "UC", "LC", "(", ")", "<", ">", "A", "B", "S", "F", "L", "TS", "TF", "TE", "COLS", "/", "SCALE", "MASK", "TABS"];

    /// <summary>Returns false when something is wrong or still incomplete.</summary>
    bool LineCommands(string verb, Screen s)
    {
        if (_topPending is null && !_lines.Any(l => l.Pending is not null)) return true;
        var ops = new List<Op>();
        var open = new Dictionary<string, (int Index, int N, bool HasN)>();
        void Bad(string c) => throw new CommandError($"Invalid line command {c}");

        (string, int, bool) Parse(string raw)
        {
            var m = LineCmd().Match(raw);
            if (!m.Success) { Bad(raw); }
            string n = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[4].Value;
            string d = m.Groups[1].Success ? m.Groups[2].Value : m.Groups[3].Value;
            if (_xedit) n = n switch { "A" => "I", "P" => "B", "F" => "A", "\"" => "R", "\"\"" => "RR", "U" => "UC", _ => n };
            if (!Singles.Contains(n) && !Blocks.ContainsKey(n)) Bad(raw);
            return (n, d == "*" ? int.MaxValue : d == "" ? (n is "(" or ")" or "<" or ">" or "((" or "))" or "<<" or ">>" ? 2 : 1) : int.Parse(d), d != "");
        }

        bool recover = verb is "RESET" or "RES" or "CANCEL" or "CAN" or "QQUIT" or "HELP" or "UNDO" or "REDO";
        try
        {
            if (_topPending is not null)
            {
                var (n, c, h) = Parse(_topPending);
                if (n is not ("I" or "A")) Bad(_topPending);
                ops.Add(new(n, c, h, 0, 0));
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Pending is not { } raw) continue;
                var (n, c, h) = Parse(raw);
                if (Blocks.TryGetValue(n, out var single))
                {
                    if (open.Remove(n, out var a)) ops.Add(new(single, a.HasN ? a.N : c, true, _lines[a.Index].Id, _lines[GroupEnd(i)].Id) { });
                    else open[n] = (i, c, h);
                    continue;
                }
                int end = GroupEnd(i);
                if (n is "D" or "C" or "M" or "X" or "O" or "UC" or "LC") for (int k = 1; k < c && end + 1 < _lines.Count; k++) end = GroupEnd(end + 1);
                ops.Add(new(n, c, h, _lines[i].Id, _lines[end].Id));
            }
        }
        catch (CommandError) when (recover) { return false; }
        if (recover) return false;
        // Scrolling, finding and so on still work while a block is half marked.
        bool mayRun = verb is not ("CUT" or "PASTE" or "CREATE" or "CRE" or "REPLACE" or "REPL" or "REP" or "COPY" or "GET" or "PUT" or "PUTD" or "END" or "RETURN" or "FILE" or "FFILE");
        if (open.Count > 0) { Say("Block command incomplete"); return mayRun; }

        var sources = ops.Where(o => o.Name is "C" or "M").ToList();
        var dests = ops.Where(o => o.Name is "A" or "B" or "O").ToList();
        if (sources.Count > 1 || dests.Count > 1 && sources.Count > 0) throw new CommandError("Conflicting line commands");

        foreach (var o in ops.Except(sources).Except(dests)) { Clear(o); Simple(o, s); }

        // Another command on the same screen may have removed a line that a copy or move points to.
        if (sources.Concat(dests).Any(o => o.Start != 0 && (IndexOf(o.Start) < 0 || IndexOf(o.End) < 0)))
        {
            foreach (var o in sources.Concat(dests)) Clear(o);
            throw new CommandError("Copy or move line was deleted");
        }

        bool takesSource = verb is "CUT" or "CREATE" or "CRE" or "REPLACE" or "REPL" or "REP" or "PUT" or "PUTD";
        bool takesDest = verb is "PASTE" or "COPY" or "GET";
        if (sources.Count == 1 && dests.Count == 1)
        {
            Clear(sources[0]); Clear(dests[0]);
            try { MoveCopy(sources[0], dests[0]); }
            catch (CommandError) { SetPending(sources[0]); SetPending(dests[0]); throw; }
        }
        else if (sources.Count == 1)
        {
            if (!takesSource) { Say("MOVE/COPY is pending"); return mayRun; }
            Clear(sources[0]);
            _source = (sources[0], Range(sources[0]));
        }
        else if (dests.Count == 1)
        {
            if (!takesDest || dests[0].Name == "O") { Say("MOVE/COPY is pending"); return mayRun; }
            Clear(dests[0]); _dest = dests[0];
        }
        return true;
    }

    void Clear(Op o)
    {
        if (o.Start == 0) { _topPending = null; return; }
        foreach (var id in new[] { o.Start, o.End })
        {
            int i = IndexOf(id);
            if (i < 0) continue;
            i = GroupStart(i);
            if (i >= 0) _lines[i] = _lines[i] with { Pending = null };
            i = IndexOf(id); if (_lines[i].Pending is not null) _lines[i] = _lines[i] with { Pending = null };
        }
    }

    void SetPending(Op o)
    {
        if (o.Start == 0) { _topPending = o.Name; return; }
        int a = IndexOf(o.Start), b = IndexOf(o.End);
        bool block = a != b;
        _lines[a] = _lines[a] with { Pending = block ? o.Name + o.Name : o.Name };
        if (block) _lines[b] = _lines[b] with { Pending = o.Name + o.Name };
    }

    List<Line> Range(Op o) { int a = IndexOf(o.Start), b = IndexOf(o.End); return _lines.GetRange(a, b - a + 1); }

    void RemoveRange(int a, int count)
    {
        // Keep the view anchored if lines above it disappear.
        int first = _top - 1;
        _lines.RemoveRange(a, count);
        if (a < first) _top -= Math.Min(count, first - a);
        _top = Math.Clamp(_top, 0, Bottom);
        Touch();
    }

    static List<Line> Copies(IEnumerable<Line> src, int times = 1)
    {
        var data = src.Where(l => l.Kind == LineKind.Data).ToList();
        return Enumerable.Range(0, times).SelectMany(_ => data.Select(l => l.Copy())).ToList();
    }

    void Simple(Op o, Screen s)
    {
        int a = o.Start == 0 ? -1 : IndexOf(o.Start), b = o.Start == 0 ? -1 : IndexOf(o.End);
        if (o.Start != 0 && (a < 0 || b < 0)) return;     // removed by an earlier command
        int n = Math.Min(o.N, 10000);
        switch (o.Name)
        {
            case "I" or "TE":
                int at = a < 0 ? 0 : GroupEnd(a) + 1;
                int count = o.Name == "TE" && !o.HasN ? LastRow(s) - FirstRow : Math.Max(1, n);
                int indent = InsertColumn(a < 0 ? 0 : _lines[a].Text.Length - _lines[a].Text.TrimStart().Length);
                var fresh = Enumerable.Range(0, count).Select(_ => NewInsert()).ToList();
                _lines.InsertRange(at, fresh); _blockState = null;
                Want(fresh[0].Id, indent);
                break;
            case "D": RemoveRange(a, b - a + 1); break;
            case "R": _lines.InsertRange(b + 1, Copies(_lines.GetRange(a, b - a + 1), Math.Max(1, n))); Touch(); break;
            case "X": for (int i = a; i <= b; i++) _lines[i] = _lines[i] with { Excluded = true }; break;
            case "S" or "F" or "L":
                if (!_lines[a].Excluded) { Say("Use on excluded lines"); break; }
                int e = GroupEnd(a), size = e - a + 1;
                int k = Math.Min(n, size);
                if (o.Name == "S" && !o.HasN) k = size;
                var pick = o.Name == "L" ? Enumerable.Range(e - k + 1, k)
                    : o.Name == "F" ? Enumerable.Range(a, k)
                    : Enumerable.Range(a, size).OrderBy(i => _lines[i].Text.Length - _lines[i].Text.TrimStart().Length).Take(k);  // least indented first
                foreach (int i in pick.ToList()) _lines[i] = _lines[i] with { Excluded = false };
                break;
            case "UC" or "LC":
                for (int i = a; i <= b; i++) if (_lines[i].Kind == LineKind.Data) Update(i, o.Name == "UC" ? _lines[i].Text.ToUpperInvariant() : _lines[i].Text.ToLowerInvariant());
                break;
            case "(" or ")" or "<" or ">":
                for (int i = a; i <= b; i++) if (_lines[i].Kind == LineKind.Data) Shift(i, o.Name[0], n);
                break;
            case "COLS" or "SCALE": _lines.Insert(a, new Line("", LineKind.Cols)); _blockState = null; break;
            case "MASK": ShowMask(a); break;
            case "TABS": ShowSetting(LineKind.Tabs, a); break;
            case "/": _top = a + 1; break;
            case "TS": SplitLine(a); break;
            case "TF": Flow(a, o.HasN ? n : _boundR > 0 ? _boundR : 72); break;
        }
    }

    void Shift(int i, char dir, int n)
    {
        string t = _lines[i].Text;
        if (dir is '>' or ')') { if (t != "") Update(i, new string(' ', n) + t); return; }
        int lead = t.Length - t.TrimStart(' ').Length;
        if (dir == '(') { Update(i, t.Length <= n ? "" : t[n..]); return; }
        Update(i, t[Math.Min(lead, n)..]);           // data shift never loses text, it stops and marks the line
        if (lead < n && t != "") _lines[i] = _lines[i] with { Flag = "==ERR>" };
    }

    void SplitLine(int i)
    {
        if (!_curInData || _lines[i].Id != _curLine) throw new CommandError("Put the cursor where the line should split");
        if (_lines[i].Kind != LineKind.Data) throw new CommandError("Not a line of the file");
        string t = _lines[i].Text;
        int c = Math.Min(_curCol, t.Length);
        int indent = Math.Min(t.Length - t.TrimStart().Length, c);
        string rest = t[c..].TrimStart();
        var l = new Line(rest == "" ? "" : new string(' ', indent) + rest);
        Update(i, t[..c].TrimEnd());
        _lines.Insert(i + 1, l); Touch();
        Want(l.Id, indent);
    }

    void Flow(int i, int width)
    {
        static int Indent(string t) => t.Length - t.TrimStart().Length;
        if (_lines[i].Text.Trim() == "") return;
        int end = i, hang = i + 1 < _lines.Count && _lines[i + 1].Text.Trim() != "" ? Indent(_lines[i + 1].Text) : Indent(_lines[i].Text);
        while (end + 1 < _lines.Count && _lines[end + 1] is { Kind: LineKind.Data, Excluded: false } l && l.Text.Trim() != "" && Indent(l.Text) == hang) end++;
        var words = _lines.GetRange(i, end - i + 1).SelectMany(l => l.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var made = new List<string>();
        string cur = new(' ', Indent(_lines[i].Text)); bool any = false;
        foreach (var word in words)
        {
            if (any && cur.Length + 1 + word.Length > width) { made.Add(cur); cur = new string(' ', hang); any = false; }
            cur += (any ? " " : "") + word; any = true;
        }
        made.Add(cur);
        var first = _lines[i] with { Text = made[0] };
        _lines.RemoveRange(i, end - i + 1);
        _lines.Insert(i, first);
        _lines.InsertRange(i + 1, made.Skip(1).Select(t => new Line(t)));
        Touch();
    }

    void MoveCopy(Op src, Op dst)
    {
        int a = IndexOf(src.Start), b = IndexOf(src.End);
        int d1 = dst.Start == 0 ? -1 : IndexOf(dst.Start), d2 = dst.Start == 0 ? -1 : IndexOf(dst.End);
        if (src.Name == "M" && dst.Start != 0 && d1 <= b && d2 >= a) throw new CommandError("Destination is inside the moved lines");
        var block = Range(src);
        int times = dst.Name == "O" ? 1 : Math.Clamp(dst.N, 1, 1000);
        var add = Copies(block, times);
        if (dst.Name == "O")
        {
            var data = block.Where(l => l.Kind == LineKind.Data).ToList();
            for (int i = d1; i <= d2 && data.Count > 0; i++)
            {
                if (_lines[i].Kind != LineKind.Data) continue;
                string over = data[(i - d1) % data.Count].Text, t = _lines[i].Text;
                if (dst.Start == dst.End && i - d1 >= data.Count) break;
                var chars = t.PadRight(over.Length).ToCharArray();
                for (int c = 0; c < over.Length; c++) if (chars[c] == ' ') chars[c] = over[c];
                Update(i, new string(chars).TrimEnd());
            }
        }
        else
        {
            int at = dst.Name == "B" ? d1 : d1 < 0 ? 0 : d2 + 1;
            _lines.InsertRange(at, add); Touch();
        }
        if (src.Name == "M") RemoveRange(IndexOf(src.Start), block.Count);
        if (dst.Name != "O" && add.Count > 0) Want(add[0].Id, 0, true);
    }
}
