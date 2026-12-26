using System.Text;
using System.Text.RegularExpressions;
namespace Edit3270.Core;

public sealed class CommandError(string msg) : Exception(msg);

public readonly record struct Token(string Text, bool Quoted, char Type)
{
    static readonly Regex Rx = new("""(?<p>[CXTPR])?(?<q>['"])(?<s>(?:\k<q>\k<q>|(?!\k<q>).)*)\k<q>(?<p2>[CXTPR](?!\S))?|(?<w>\S+)""", RegexOptions.IgnoreCase);
    public static List<Token> Split(string s)
    {
        var list = new List<Token>();
        foreach (Match m in Rx.Matches(s))
        {
            if (m.Groups["w"].Success) { list.Add(new(m.Value, false, ' ')); continue; }
            var q = m.Groups["q"].Value;
            var t = m.Groups["p"].Success ? m.Groups["p"].Value : m.Groups["p2"].Value;
            list.Add(new(m.Groups["s"].Value.Replace(q + q, q), true, t == "" ? ' ' : char.ToUpperInvariant(t[0])));
        }
        return list;
    }
}

/// <summary>Operands shared by FIND, CHANGE and EXCLUDE.</summary>
public sealed class FindSpec
{
    public string Text = "", To = "", Direction = "NEXT", Where = "CHARS";
    public char Type = ' ', ToType = ' ';
    public bool HasText, HasTo;
    public bool? Excluded;                 // X / NX
    public int Col1, Col2;
    public string? Label1, Label2;
    Regex? _rx;

    public static FindSpec Parse(string args, int strings, FindSpec? previous)
    {
        var spec = new FindSpec();
        int need = strings;
        foreach (var t in Token.Split(args))
        {
            var u = t.Text.ToUpperInvariant();
            if (!t.Quoted && u is "ALL" or "NEXT" or "FIRST" or "LAST" or "PREV" && !t.Quoted) { spec.Direction = u; continue; }
            if (!t.Quoted && u is "CHARS" or "WORD" or "PREFIX" or "SUFFIX" && !t.Quoted) { spec.Where = u; continue; }
            if (!t.Quoted && u is "X" or "EX" && !t.Quoted) { spec.Excluded = true; continue; }
            if (!t.Quoted && u == "NX") { spec.Excluded = false; continue; }
            if (!t.Quoted && u.Length > 1 && u[0] == '.' && char.IsLetter(u[1]))
            {
                if (spec.Label1 is null) spec.Label1 = u; else spec.Label2 = u;
                continue;
            }
            if (need > 0)
            {
                need--;
                bool star = !t.Quoted && t.Text == "*";
                if (!spec.HasText)
                {
                    if (star && previous is null) throw new CommandError("No previous string to repeat");
                    spec.Text = star ? previous!.Text : t.Text; spec.Type = star ? previous!.Type : t.Type; spec.HasText = true;
                }
                else
                {
                    if (star && previous is not { HasTo: true }) throw new CommandError("No previous change to repeat");
                    spec.To = star ? previous!.To : t.Text; spec.ToType = star ? previous!.ToType : t.Type; spec.HasTo = true;
                }
                continue;
            }
            if (!t.Quoted && int.TryParse(u, out int n) && n > 0)
            {
                if (spec.Col1 == 0) spec.Col1 = n; else if (spec.Col2 == 0) spec.Col2 = n; else throw new CommandError("Too many columns");
                continue;
            }
            throw new CommandError($"Invalid operand {t.Text} - use quotes");
        }
        if (spec.HasText && spec.Text == "") throw new CommandError("Search string is empty");
        if (spec.Col2 > 0 && spec.Col2 < spec.Col1) (spec.Col1, spec.Col2) = (spec.Col2, spec.Col1);
        if (spec.HasText) _ = spec.Rx;
        if (spec.ToType == 'X') { spec.To = Hex(spec.To); spec.ToType = ' '; }
        return spec;
    }

    public string Describe => $"{Where} {(Type == ' ' ? "" : Type)}'{Text}'";

    static string Hex(string h)
    {
        try { return Encoding.Latin1.GetString(Convert.FromHexString(h)); }
        catch (FormatException) { throw new CommandError("Invalid hexadecimal string"); }
    }

    Regex Rx => _rx ??= Build();
    Regex Build()
    {
        string p = Type switch
        {
            'R' => Text,
            'X' => Regex.Escape(Hex(Text)),
            'P' => string.Concat(Text.Select(c => c switch
            {
                '=' => ".", '^' => @"[^ ]", '.' => @"[\x00-\x1f\x7f-\x9f]", '#' => "[0-9]", '-' => "[^0-9]",
                '@' => @"\p{L}", '<' => @"\p{Ll}", '>' => @"\p{Lu}", '$' => @"[^\p{L}0-9 ]", _ => Regex.Escape(c.ToString())
            })),
            _ => Regex.Escape(Text)
        };
        p = Where switch
        {
            "WORD" => $@"(?<![\w@#$])(?:{p})(?![\w@#$])",
            "PREFIX" => $@"(?<![\w@#$])(?:{p})(?=[\w@#$])",
            "SUFFIX" => $@"(?<=[\w@#$])(?:{p})(?![\w@#$])",
            _ => p
        };
        var o = RegexOptions.CultureInvariant;
        if (Type is ' ' or 'T') o |= RegexOptions.IgnoreCase;
        try { return new Regex(p, o, TimeSpan.FromSeconds(2)); }
        catch (ArgumentException) { throw new CommandError("Invalid regular expression"); }
    }

    public List<(int Start, int Len)> Hits(string text, int boundLeft = 0, int boundRight = 0)
    {
        var hits = new List<(int, int)>();
        int lo = Col1 > 0 ? Col1 - 1 : Math.Max(0, boundLeft - 1);
        int hi = Col1 > 0 ? (Col2 > 0 ? Col2 : int.MaxValue) : (boundRight > 0 ? boundRight : int.MaxValue);
        bool exact = Col1 > 0 && Col2 == 0;    // one column: the string must start there
        int pos = Math.Min(lo, text.Length);
        while (pos <= text.Length)
        {
            Match m;
            try { m = Rx.Match(text, pos); } catch (RegexMatchTimeoutException) { throw new CommandError("Regular expression took too long"); }
            if (!m.Success || (exact && m.Index > lo)) break;
            if (m.Length == 0 || m.Index + m.Length > hi) { pos = m.Index + 1; continue; }
            hits.Add((m.Index, m.Length));
            pos = m.Index + m.Length;
        }
        return hits;
    }

    public string Replacement(string found) => ToType != 'P' ? To
        : string.Concat(To.Select((c, i) => i >= found.Length ? (c is '=' or '<' or '>' ? "" : c.ToString())
            : c switch { '=' => found[i].ToString(), '>' => char.ToUpperInvariant(found[i]).ToString(), '<' => char.ToLowerInvariant(found[i]).ToString(), _ => c.ToString() }));
}
