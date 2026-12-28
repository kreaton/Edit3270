namespace Edit3270.Core;

public enum Hue : byte { Green, Red, Blue, Pink, Turquoise, Yellow, White, Neutral }

/// <summary>The keys that make a 3270 send its screen to the host.</summary>
public enum Aid
{
    Enter, PF1, PF2, PF3, PF4, PF5, PF6, PF7, PF8, PF9, PF10, PF11, PF12,
    PF13, PF14, PF15, PF16, PF17, PF18, PF19, PF20, PF21, PF22, PF23, PF24
}

public static class AidExtensions
{
    /// <summary>PF13 to PF24 as PF1 to PF12, for the panels where they do the same.</summary>
    public static Aid Unshifted(this Aid aid) => aid > Aid.PF12 ? aid - 12 : aid;
}

public enum FieldKind { Command, Scroll, Prefix, Data, Directory, FileName, Select, Key }

public struct Cell
{
    public char Ch;          // '\0' is a 3270 null: shows blank, gives way to inserted text
    public Hue Color;
    public bool Reverse, Underline;
    public bool Touched;     // typed by the user since the last host write
    public short Field;      // 0 = protected, otherwise index into Fields + 1
}

public sealed class Field(FieldKind kind, int row, int col, int length, int tag)
{
    public FieldKind Kind => kind;
    public int Row => row;
    public int Col => col;
    public int Length => length;
    public int Tag => tag;   // line index, list index...
    public bool Modified;    // the 3270 "modified data tag"
}

/// <summary>
/// A block-mode 3270 display: typing only changes this buffer. The "host" (a panel)
/// reads modified fields when an Enter or PF key arrives, then rewrites the screen.
/// </summary>
public sealed class Screen
{
    public int Rows { get; private set; }
    public int Cols { get; private set; }
    public Cell[] Cells { get; private set; }
    public List<Field> Fields { get; } = [];
    public int Row, Col;
    public bool InsertMode;
    public string Inhibit = "";
    public List<int> TabStops { get; } = [];     // screen columns where Tab stops inside a data field

    public Screen(int rows, int cols) { Rows = rows; Cols = cols; Cells = new Cell[rows * cols]; }

    public void Resize(int rows, int cols)
    {
        Rows = rows; Cols = cols; Cells = new Cell[rows * cols];
        Row = Math.Min(Row, rows - 1); Col = Math.Min(Col, cols - 1);
        Fields.Clear();
    }

    public void Clear() { Array.Clear(Cells); Fields.Clear(); TabStops.Clear(); Inhibit = ""; }

    public ref Cell At(int r, int c) => ref Cells[r * Cols + c];

    public void Put(int r, int c, string text, Hue hue = Hue.Green, bool reverse = false)
    {
        if (r < 0 || r >= Rows) return;
        for (int i = 0; i < text.Length; i++)
        {
            if (c + i < 0 || c + i >= Cols) continue;
            ref var cell = ref At(r, c + i);
            cell.Ch = text[i]; cell.Color = hue; cell.Reverse = reverse;
        }
    }

    public Field AddField(FieldKind kind, int r, int c, int len, string text, Hue hue, int tag = 0, bool underline = false)
    {
        len = Math.Min(len, Cols - c);
        var f = new Field(kind, r, c, len, tag);
        Fields.Add(f);
        for (int i = 0; i < len; i++)
            At(r, c + i) = new Cell { Ch = i < text.Length ? text[i] : '\0', Color = hue, Underline = underline, Field = (short)Fields.Count };
        return f;
    }

    public Field? FieldAt(int r, int c)
    {
        int f = At(r, c).Field;
        return f == 0 ? null : Fields[f - 1];
    }
    public Field? Current => FieldAt(Row, Col);

    /// <summary>Field contents: interior nulls become blanks, trailing nulls vanish.</summary>
    public string Read(Field f)
    {
        var a = new char[f.Length];
        for (int i = 0; i < f.Length; i++) a[i] = At(f.Row, f.Col + i).Ch;
        return new string(a).TrimEnd('\0').Replace('\0', ' ');
    }

    /// <summary>Only what was typed, so "d5" over 000100 is D5 and not D50100.</summary>
    public string ReadTouched(Field f)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < f.Length; i++)
        {
            var c = At(f.Row, f.Col + i);
            if (c.Touched && c.Ch != '\0') sb.Append(c.Ch);
        }
        return sb.ToString().Trim();
    }

    public string RowText(int r)
    {
        var a = new char[Cols];
        for (int c = 0; c < Cols; c++) { var ch = At(r, c).Ch; a[c] = ch == '\0' ? ' ' : ch; }
        return new string(a).TrimEnd();
    }

    // ---- local keyboard actions, no host involved ----

    public void Type(char ch)
    {
        var f = Current;
        if (f is null) { Inhibit = "X <-o->"; return; }
        int off = Col - f.Col;
        if (InsertMode && !MakeRoom(f, off)) { Inhibit = "X o>"; return; }
        for (int i = off - 1; i >= 0; i--)           // nulls to the left turn into real blanks
        {
            ref var p = ref At(f.Row, f.Col + i);
            if (p.Ch != '\0') break;
            p.Ch = ' ';
        }
        ref var cell = ref At(Row, Col);
        cell.Ch = ch; cell.Touched = true; f.Modified = true; Inhibit = "";
        Advance();
        if (f.Kind != FieldKind.Data && Current != f) Tab();
    }

    public void TypeText(string s) { foreach (var ch in s) if (Current is not null) Type(ch); }

    bool MakeRoom(Field f, int off)
    {
        int end = f.Row * Cols + f.Col + f.Length - 1, pos = f.Row * Cols + f.Col + off;
        if (Cells[end].Ch is not ('\0' or ' ') && !(f.Kind == FieldKind.Prefix)) return false;
        for (int i = end; i > pos; i--) { Cells[i].Ch = Cells[i - 1].Ch; Cells[i].Touched = Cells[i - 1].Touched; }
        return true;
    }

    void Advance() { if (++Col >= Cols) { Col = 0; Row = (Row + 1) % Rows; } }

    public void Delete()
    {
        var f = Current;
        if (f is null) { Inhibit = "X <-o->"; return; }
        int end = f.Row * Cols + f.Col + f.Length - 1;
        for (int i = Row * Cols + Col; i < end; i++) { Cells[i].Ch = Cells[i + 1].Ch; Cells[i].Touched = Cells[i + 1].Touched; }
        Cells[end].Ch = '\0'; Cells[end].Touched = false;
        f.Modified = true; Inhibit = "";
    }

    public void Backspace()
    {
        int r = Row, c = Col - 1;
        if (c < 0) { c = Cols - 1; r = (r + Rows - 1) % Rows; }
        var f = FieldAt(r, c);
        if (f is null || (Current is { } cur && cur != f)) { Inhibit = "X <-o->"; return; }
        Row = r; Col = c; Delete();
    }

    public void EraseEof()
    {
        var f = Current;
        if (f is null) { Inhibit = "X <-o->"; return; }
        for (int c = Col; c < f.Col + f.Length; c++) { ref var x = ref At(Row, c); x.Ch = '\0'; x.Touched = false; }
        f.Modified = true; Inhibit = "";
    }

    public void Move(int dr, int dc)
    {
        Inhibit = "";
        int p = Row * Cols + Col + dr * Cols + dc, n = Rows * Cols;
        p = ((p % n) + n) % n;
        Row = p / Cols; Col = p % Cols;
    }

    int Pos(Field f) => f.Row * Cols + f.Col;
    void GoTo(Field? f) { Inhibit = ""; if (f is not null) { Row = f.Row; Col = f.Col; } }

    public void Tab()
    {
        if (Current is { Kind: FieldKind.Data } && TabStops.Where(c => c > Col).DefaultIfEmpty(-1).Min() is >= 0 and var stop) { Inhibit = ""; Col = stop; return; }
        int p = Row * Cols + Col;
        GoTo(Fields.Where(f => Pos(f) > p).MinBy(Pos) ?? Fields.MinBy(Pos));
    }
    public void BackTab()
    {
        if (Current is { Kind: FieldKind.Data } f && TabStops.Where(c => c < Col && c > f.Col).DefaultIfEmpty(-1).Max() is >= 0 and var stop) { Inhibit = ""; Col = stop; return; }
        int p = Row * Cols + Col;
        GoTo(Fields.Where(x => Pos(x) < p).MaxBy(Pos) ?? Fields.MaxBy(Pos));
    }
    /// <summary>3270 New Line key: first input field on a following row.</summary>
    public void NewLine() => GoTo(Fields.Where(f => f.Row > Row).MinBy(Pos) ?? Fields.MinBy(Pos));
    public void Home() => GoTo(Fields.FirstOrDefault(f => f.Kind == FieldKind.Command) ?? Fields.MinBy(Pos));
    public void EndOfField()
    {
        if (Current is { } f) { Col = Math.Min(f.Col + Read(f).TrimEnd().Length, f.Col + f.Length - 1); }
    }
}
