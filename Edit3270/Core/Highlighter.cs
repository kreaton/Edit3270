namespace Edit3270.Core;

/// <summary>Small line tokenizer in the spirit of ISPF HILITE AUTO.</summary>
public sealed class Highlighter
{
    readonly HashSet<string> _words;
    readonly string[] _line;
    readonly bool _block, _jcl, _cobol, _bal, _markup, _strings = true;
    public string Name { get; }

    static HashSet<string> W(string s) => new(s.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

    Highlighter(string name, string words, string[] line, bool block)
    {
        Name = name; _words = W(words); _line = line; _block = block;
        _jcl = name == "JCL"; _cobol = name == "COBOL"; _bal = name == "BAL"; _markup = name == "MARKUP";
        if (name == "TEXT") _strings = false;
    }

    const string CWords = "abstract as async await base bool break byte case catch char class const continue decimal default delegate do double else enum event extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly record ref return sealed short sizeof static string struct switch this throw true try typeof uint ulong unsafe using var virtual void volatile while yield function let import export from extends implements package final boolean auto unsigned typedef include define func fn mut pub impl use match";

    public static Highlighter For(string path, string firstLine)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is ".jcl" or ".prc" or ".proc" || (firstLine.StartsWith("//") && firstLine.Contains(" JOB "))) return new("JCL", "JOB EXEC DD PROC PEND SET IF THEN ELSE ENDIF INCLUDE JCLLIB OUTPUT PGM DSN DISP SYSOUT SPACE UNIT DCB", [], false);
        if (ext is ".bal" or ".mlc" or ".hlasm") return new("BAL", "", [], false);
        if (ext is ".rexx" or ".rex" or ".exec" or ".xedit" || firstLine.Contains("REXX", StringComparison.OrdinalIgnoreCase)) return new("REXX", "address arg by call do drop else end exit expose forever if interpret iterate leave nop numeric options otherwise parse procedure pull push queue return say select signal then to trace until upper value var when while with", [], true);
        if (ext is ".cbl" or ".cob" or ".cpy") return new("COBOL", "IDENTIFICATION ENVIRONMENT DATA PROCEDURE DIVISION SECTION PROGRAM-ID AUTHOR WORKING-STORAGE LINKAGE FILE CONFIGURATION INPUT-OUTPUT FILE-CONTROL SELECT ASSIGN FD PIC PICTURE VALUE OCCURS REDEFINES COMP COMP-3 COPY MOVE TO FROM ADD SUBTRACT MULTIPLY DIVIDE COMPUTE IF ELSE END-IF EVALUATE WHEN END-EVALUATE PERFORM UNTIL VARYING END-PERFORM READ END-READ WRITE OPEN CLOSE INPUT OUTPUT DISPLAY ACCEPT CALL USING GO STOP RUN EXIT GOBACK NOT AND OR AT END", [], false);
        if (ext is ".cs" or ".c" or ".h" or ".cpp" or ".hpp" or ".java" or ".js" or ".ts" or ".tsx" or ".jsx" or ".go" or ".rs" or ".css") return new(ext[1..].ToUpperInvariant(), CWords, ext == ".css" ? [] : ["//"], true);
        if (ext is ".sql") return new("SQL", "select from where and or not in is null insert into values update set delete create table index view drop alter add primary key foreign references join inner left right outer on group by order having union all distinct as case when then else end commit rollback begin declare", ["--"], true);
        if (ext is ".py") return new("PYTHON", "and as assert async await break class continue def del elif else except False finally for from global if import in is lambda None nonlocal not or pass raise return True try while with yield", ["#"], false);
        if (ext is ".sh" or ".bash" or ".ps1" or ".yml" or ".yaml" or ".toml" or ".ini" or ".conf") return new("SCRIPT", "if then else elif fi for do done while until case esac function return exit in true false null param foreach", ["#"], false);
        if (ext is ".json") return new("JSON", "true false null", [], false);
        if (ext is ".xml" or ".html" or ".htm" or ".csproj" or ".axaml" or ".xaml" or ".svg") return new("MARKUP", "", [], false);
        return new("TEXT", "", [], false);
    }

    /// <summary>For each line, whether it starts inside a /* */ comment.</summary>
    public bool[] BlockState(List<Line> lines)
    {
        var st = new bool[lines.Count];
        if (!_block) return st;
        bool inside = false;
        for (int i = 0; i < lines.Count; i++) { st[i] = inside; if (lines[i].Kind == LineKind.Data) Scan(lines[i].Text, ref inside, null); }
        return st;
    }

    public Hue[] Paint(string s, bool inside)
    {
        var h = new Hue[s.Length];
        if (_strings) Scan(s, ref inside, h);
        return h;
    }

    /// <summary>Name, operation, operands and remarks, each separated by blanks.</summary>
    static void Assembler(string s, Action<int, int, Hue> fill)
    {
        if (s.StartsWith('*') || s.StartsWith(".*")) { fill(0, s.Length, Hue.Turquoise); return; }
        int i = 0;
        while (i < s.Length && s[i] != ' ') i++;
        while (i < s.Length && s[i] == ' ') i++;
        int from = i;
        while (i < s.Length && s[i] != ' ') i++;
        fill(from, i, Hue.Red);
        while (i < s.Length && s[i] == ' ') i++;
        while (i < s.Length && s[i] != ' ')
        {
            from = i;
            // L'FIELD is the length of a field, not the start of a string
            bool attribute = i > 0 && "LTSIKNDO".Contains(char.ToUpperInvariant(s[i - 1])) && (i < 2 || !char.IsLetterOrDigit(s[i - 2]))
                && i + 1 < s.Length && (char.IsLetter(s[i + 1]) || "&@#$_".Contains(s[i + 1]));
            if (s[i] == '\'' && !attribute)
            {
                int e = s.IndexOf('\'', i + 1);
                i = e < 0 ? s.Length : e + 1;
                fill(from, i, Hue.White);
            }
            else if (char.IsLetter(s[i])) while (i < s.Length && (char.IsLetterOrDigit(s[i]) || "@#$_".Contains(s[i]))) i++;
            else if (char.IsDigit(s[i])) { while (i < s.Length && char.IsDigit(s[i])) i++; fill(from, i, Hue.Pink); }
            else { if ("()=+-*/,".Contains(s[i])) fill(i, i + 1, Hue.Yellow); i++; }
        }
        fill(i, s.Length, Hue.Turquoise);
    }

    void Scan(string s, ref bool inside, Hue[]? h)
    {
        void Fill(int a, int b, Hue c) { if (h is not null) for (int k = a; k < b && k < h.Length; k++) h[k] = c; }
        if (_jcl && s.StartsWith("//*") || _cobol && s.Length > 6 && s[6] is '*' or '/' && _cobol) { Fill(0, s.Length, Hue.Turquoise); return; }
        if (_bal) { Assembler(s, Fill); return; }
        for (int i = 0; i < s.Length;)
        {
            if (inside)
            {
                int e = s.IndexOf("*/", i, StringComparison.Ordinal);
                int stop = e < 0 ? s.Length : e + 2;
                Fill(i, stop, Hue.Turquoise); if (e >= 0) inside = false; i = stop; continue;
            }
            char c = s[i];
            if (_block && c == '/' && i + 1 < s.Length && s[i + 1] == '*') { inside = true; Fill(i, i + 2, Hue.Turquoise); i += 2; continue; }
            int at = i;
            if (_line.Any(m => string.CompareOrdinal(s, at, m, 0, m.Length) == 0)) { Fill(i, s.Length, Hue.Turquoise); return; }
            if (_markup)
            {
                if (c == '<') { int e = i + 1; while (e < s.Length && !char.IsWhiteSpace(s[e]) && s[e] != '>') e++; Fill(i, e, Hue.Red); i = e; continue; }
                if (c == '>') { Fill(i, i + 1, Hue.Red); i++; continue; }
                if (c != '"') { i++; continue; }
            }
            if (c is '"' or '\'' or '`')
            {
                int e = i + 1;
                while (e < s.Length && s[e] != c) e += s[e] == '\\' && !_jcl && !_cobol ? 2 : 1;
                e = Math.Min(e + 1, s.Length); Fill(i, e, Hue.White); i = e; continue;
            }
            if (char.IsLetter(c) || c == '_')
            {
                int e = i; while (e < s.Length && (char.IsLetterOrDigit(s[e]) || s[e] == '_' || s[e] == '-' && _cobol)) e++;
                if (_words.Contains(s[i..e])) Fill(i, e, Hue.Red);
                i = e; continue;
            }
            if (char.IsDigit(c)) { int e = i; while (e < s.Length && (char.IsLetterOrDigit(s[e]) || s[e] == '.')) e++; Fill(i, e, Hue.Pink); i = e; continue; }
            if ("(){}[]=+*/<>|&!;,".Contains(c)) Fill(i, i + 1, Hue.Yellow);
            i++;
        }
    }
}
