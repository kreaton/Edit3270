using System.Text;
namespace Edit3270.Core;

public enum LineKind : byte { Data, Insert, Cols, Note, Mask, Tabs }

public sealed record Line(string Text, LineKind Kind = LineKind.Data)
{
    static long _next;
    public long Id { get; init; } = Interlocked.Increment(ref _next);
    public bool Excluded { get; init; }
    public string? Label { get; init; }
    public string? Flag { get; init; }      // ==CHG> or ==ERR>
    public string? Pending { get; init; }   // line command waiting for its partner
    public string? Eol { get; init; }       // only when it differs from the file's usual ending
    /// <summary>With TABS ON X'09': the text as shown when it was read, and the same text with its tab characters. Stale once Text differs from Shown.</summary>
    public (string Shown, string Raw)? Tabbed { get; init; }
    public Line Copy() => new(Text) { Eol = Eol, Tabbed = Tabbed };
}

/// <summary>Reads and writes text while keeping encoding, BOM and line endings as they were.</summary>
public sealed class FileFormat
{
    public Encoding Encoding = new UTF8Encoding(false);
    public string Eol = Environment.NewLine;
    public bool FinalEol = true;
    public DateTime? Stamp;
    public string Name => (Encoding is UTF8Encoding ? "UTF-8" : Encoding.WebName.ToUpperInvariant()) + (Eol == "\n" ? " LF" : " CRLF");

    public static (List<Line>, FileFormat) Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var (lines, fmt) = Parse(bytes);
        fmt.Stamp = File.GetLastWriteTimeUtc(path);
        return (lines, fmt);
    }

    public static (List<Line>, FileFormat) Parse(byte[] b)
    {
        var fmt = new FileFormat();
        string text;
        if (b.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) fmt.Encoding = new UTF8Encoding(true);
        else if (b.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE })) fmt.Encoding = new UnicodeEncoding(false, true);
        else if (b.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF })) fmt.Encoding = new UnicodeEncoding(true, true);
        int skip = fmt.Encoding.GetPreamble().Length;
        try
        {
            text = fmt.Encoding is UTF8Encoding
                ? new UTF8Encoding(false, true).GetString(b, skip, b.Length - skip)
                : fmt.Encoding.GetString(b, skip, b.Length - skip);
        }
        catch (DecoderFallbackException) { fmt.Encoding = Encoding.Latin1; text = Encoding.Latin1.GetString(b); }

        var raw = new List<(string, string)>();
        int start = 0, crlf = 0, lf = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '\n') continue;
            bool cr = i > start && text[i - 1] == '\r';
            raw.Add((text[start..(cr ? i - 1 : i)], cr ? "\r\n" : "\n"));
            if (cr) crlf++; else lf++;
            start = i + 1;
        }
        if (crlf + lf > 0) fmt.Eol = crlf > lf ? "\r\n" : "\n";
        if (start < text.Length) { raw.Add((text[start..], fmt.Eol)); fmt.FinalEol = false; }
        return (raw.Select(r => new Line(r.Item1) { Eol = r.Item2 == fmt.Eol ? null : r.Item2 }).ToList(), fmt);
    }

    /// <summary>Returns true if the encoding had to be widened to UTF-8.</summary>
    public bool Encode(IReadOnlyList<Line> data, out byte[] bytes)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < data.Count; i++)
        {
            sb.Append(data[i].Text);
            if (i < data.Count - 1 || FinalEol) sb.Append(data[i].Eol ?? Eol);
        }
        var s = sb.ToString();
        bool widened = false;
        if (Encoding.CodePage == Encoding.Latin1.CodePage && s.Any(c => c > 255)) { Encoding = new UTF8Encoding(false); widened = true; }
        bytes = [.. Encoding.GetPreamble(), .. Encoding.GetBytes(s)];
        return widened;
    }
}
