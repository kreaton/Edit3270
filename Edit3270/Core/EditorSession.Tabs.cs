using System.Text;
namespace Edit3270.Core;

/// <summary>
/// Tab stops, and tab characters shown lined up. With TABS ON X'09' the lines in memory hold blanks where the file
/// has tabs. Each line remembers its original, so a line that is not changed is saved byte for byte as it was.
/// </summary>
public sealed partial class EditorSession
{
    string _tabs = "";       // the =TABS> line: '-' or '_' stops in its own column, '*' in the one after
    int[] _stops = [];       // the same as sorted columns, counted from 0
    bool _tabChars;          // TABS ON X'09'

    void Tabs(string arg)
    {
        string a = arg.ToUpperInvariant();
        if (a == "OFF") { SetTabs("", false); _lines.RemoveAll(l => l.Kind == LineKind.Tabs); _blockState = null; Say("TABS OFF"); return; }
        if (a is "ON" or "ON X'09'" or "X'09'")
        {
            SetTabs(_stops.Length == 0 ? Every(8) : _tabs, _tabChars || a != "ON");
            Say(_tabChars ? "TABS ON X'09'" : "TABS ON"); return;
        }
        if (a != "")
        {
            var cols = a.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(t => int.TryParse(t, out int n) && n is > 0 and <= 1000 ? n : 0).ToList();
            if (cols.Contains(0)) throw new CommandError("TABS 4, TABS 8 12 40, ON X'09' or OFF");
            if (cols.Count == 1) SetTabs(Every(cols[0]), _tabChars);
            else
            {
                var line = new string(' ', cols.Max()).ToCharArray();
                foreach (int c in cols) line[c - 1] = '-';
                SetTabs(new string(line), _tabChars);
            }
            Say("TABS set"); return;
        }
        ShowSetting(LineKind.Tabs, Math.Clamp(_top - 1, 0, _lines.Count)); if (_top == 0) _top = 1;
    }

    static string Every(int n) => string.Concat(Enumerable.Range(0, 1001).Select(i => i > 0 && i % n == 0 ? '-' : ' ')).TrimEnd();

    /// <summary>Changes the stops and tab characters setting. The undo steps change along, so they stay usable.</summary>
    void SetTabs(string tabs, bool chars)
    {
        if (tabs.Any(c => c is not (' ' or '-' or '_' or '*')))
        {
            tabs = string.Concat(tabs.Select(c => c is '-' or '_' or '*' ? c : ' ')).TrimEnd();
            Say("Mark tab stops with - or *", true);
        }
        if (chars && tabs.Trim() == "") tabs = Every(8);
        int[] stops = [.. tabs.Select((c, i) => c == ' ' ? 0 : c == '*' ? i + 1 : i).Where(c => c > 0).Distinct().Order()];
        if (_tabChars || chars)
        {
            var made = new Dictionary<Line, Line>(ReferenceEqualityComparer.Instance);      // the undo steps share their lines
            Line Convert(Line l)
            {
                if (l.Kind != LineKind.Data) return l;
                if (made.TryGetValue(l, out var done)) return done;
                string raw = Stored(l).Text;
                string text = chars ? ExpandTabs(raw, stops).Text : raw;
                return made[l] = l with { Text = text, Tabbed = chars ? (text, raw) : null };
            }
            foreach (var list in _undo.Concat(_redo).Append(_before).Select(x => x.Lines).Append(_lines).Distinct())
                for (int i = 0; i < list.Count; i++) list[i] = Convert(list[i]);
            _blockState = null;
        }
        _tabs = tabs; _stops = stops; _tabChars = chars;
    }

    /// <summary>Lines up tab characters that a paste, COPY or CHANGE has just brought in.</summary>
    void AlignTabs()
    {
        if (!_tabChars) return;
        for (int i = 0; i < _lines.Count; i++)
            if (_lines[i] is { Kind: LineKind.Data } l && l.Text.Contains('\t'))
            {
                string text = ExpandTabs(l.Text, _stops).Text;
                _lines[i] = l with { Text = text, Tabbed = (text, l.Text) };
            }
    }

    /// <summary>Blanks for tabs, and the column each tab reached. After the last stop a tab is one column wide.</summary>
    static (string Text, HashSet<int> Ends) ExpandTabs(string raw, int[] stops)
    {
        var sb = new StringBuilder(); var ends = new HashSet<int>();
        foreach (char c in raw)
        {
            if (c != '\t') { sb.Append(c); continue; }
            int next = Array.Find(stops, x => x > sb.Length);
            sb.Append(' ', next == 0 ? 1 : next - sb.Length);
            ends.Add(sb.Length);
        }
        return (sb.ToString(), ends);
    }

    /// <summary>
    /// The line as it goes into the file. A changed line gets a tab back wherever one ended and there are still
    /// blanks in front of that column. Indentation gets tabs on new lines and on lines that were indented with tabs.
    /// </summary>
    Line Stored(Line l)
    {
        string t = l.Text;
        if (!_tabChars || t.Contains('\t')) return l;
        if (l.Tabbed is { } same && same.Shown == t) return l with { Text = same.Raw };
        string raw = l.Tabbed?.Raw ?? "";
        var ends = ExpandTabs(raw, _stops).Ends;
        bool indent = raw == "" || raw[..(raw.Length - raw.TrimStart().Length)].Contains('\t');
        int lead = t.Length - t.TrimStart(' ').Length, at = 0;
        var sb = new StringBuilder();
        foreach (int stop in _stops)
        {
            if (stop > t.Length) break;
            string part = t[at..stop], kept = part.TrimEnd(' ');
            bool tab = kept.Length < part.Length && (ends.Contains(stop) || indent && stop <= lead);
            sb.Append(tab ? kept + '\t' : part);
            at = stop;
        }
        bool past = _stops.Length == 0 || at == _stops[^1];
        for (; at < t.Length; at++) sb.Append(past && t[at] == ' ' && ends.Contains(at + 1) ? '\t' : t[at]);
        return l with { Text = sb.ToString() };
    }
}
