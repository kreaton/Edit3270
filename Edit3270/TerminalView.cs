using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Edit3270.Core;

namespace Edit3270;

/// <summary>Draws the 3270 screen in the IBM 3270 font and turns keys into terminal actions.</summary>
public sealed class TerminalView : Control
{
    static readonly Typeface Face = new(new FontFamily("avares://Edit3270/Assets/3270-Regular.ttf#IBM 3270"));
    readonly Host _host;
    readonly DispatcherTimer _blink;
    bool _cursorOn = true;
    double _cw = 10, _ch = 20, _size = 16, _x0, _y0;
    (int R, int C)? _anchor, _head;
    double _wheel;

    public string Notice { get; set; } = "";
    public event Action? StateChanged;
    Screen S => _host.Screen;

    static readonly IBrush Black = new ImmutableSolidColorBrush(Color.Parse("#050805"));
    static IBrush B(string c) => new ImmutableSolidColorBrush(Color.Parse(c));
    static readonly IBrush[] ColorSet = [B("#24D830"), B("#FF5A4F"), B("#7890F0"), B("#FF8AF0"), B("#58F0F0"), B("#FFF04A"), B("#FFFFFF"), B("#B0B0B0")];
    static readonly IBrush GreenDim = B("#20C040"), GreenHi = B("#A0FFB0"), AmberDim = B("#F09000"), AmberHi = B("#FFD890");

    public TerminalView(Host host)
    {
        _host = host;
        Focusable = true; ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Ibeam);
        host.ClipboardOut = t => _ = SetClipboard(t);
        _blink = new DispatcherTimer(TimeSpan.FromMilliseconds(530), DispatcherPriority.Background, (_, _) => { _cursorOn = !_cursorOn; InvalidateVisual(); });
        _blink.Start();
    }

    async Task SetClipboard(string t)
    {
        try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } c) await c.SetTextAsync(t); }
        catch (Exception e) when (e is not OutOfMemoryException) { Notice = "System clipboard not available"; InvalidateVisual(); }
    }

    IBrush Brush(Hue h) => _host.Look switch
    {
        Look.Green => h is Hue.White or Hue.Red or Hue.Yellow ? GreenHi : GreenDim,
        Look.Amber => h is Hue.White or Hue.Red or Hue.Yellow ? AmberHi : AmberDim,
        _ => ColorSet[(int)h]
    };

    // ---------------------------------------------------------------- drawing

    FormattedText Glyphs(string t, IBrush b) => new(t, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, _size, b);

    /// <summary>Width and height of a character per unit of text size.</summary>
    static readonly Lazy<(double W, double H)> Cell = new(() =>
    {
        var probe = new FormattedText("MMMMMMMMMM", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 100, Brushes.White);
        return (probe.WidthIncludingTrailingWhitespace / 1000, probe.Height / 100);
    });
    const double StatusRows = 1.3;

    /// <summary>The largest text size at which a screen fits in an area.</summary>
    public static double TextSizeFor(Size area, int rows, int cols) =>
        Math.Max(4, Math.Min(area.Width / cols / Cell.Value.W, area.Height / (rows + StatusRows) / Cell.Value.H));

    /// <summary>The area a screen fills at a text size.</summary>
    public static Size AreaFor(double textSize, int rows, int cols) =>
        new(Math.Ceiling(textSize * Cell.Value.W * cols), Math.Ceiling(textSize * Cell.Value.H * (rows + StatusRows)));

    void Measure()
    {
        _size = TextSizeFor(Bounds.Size, S.Rows, S.Cols);
        _cw = Cell.Value.W * _size; _ch = Cell.Value.H * _size;
        _x0 = Math.Floor((Bounds.Width - _cw * S.Cols) / 2); _y0 = Math.Floor((Bounds.Height - _ch * (S.Rows + StatusRows)) / 2);
    }

    public override void Render(DrawingContext dc)
    {
        dc.FillRectangle(Black, new Rect(Bounds.Size));
        if (Bounds.Width < 10 || Bounds.Height < 10) return;
        Measure();
        var run = new StringBuilder();
        for (int r = 0; r < S.Rows; r++)
        {
            double y = _y0 + r * _ch;
            for (int c = 0; c < S.Cols;)
            {
                var first = S.At(r, c);
                bool sel = Selected(r, c);
                int start = c;
                run.Clear();
                bool ink = false;
                while (c < S.Cols)
                {
                    var x = S.At(r, c);
                    if (x.Color != first.Color || x.Reverse != first.Reverse || x.Underline != first.Underline || Selected(r, c) != sel) break;
                    char ch = Shown(x.Ch);
                    // Characters outside the font's core come from a fallback font of another width: draw them one per cell.
                    if (ch > 0x17F && ch != '─') { if (c == start) { run.Append(ch); ink = true; c++; } break; }
                    run.Append(ch); ink |= ch != ' '; c++;
                }
                var rect = new Rect(_x0 + start * _cw, y, (c - start) * _cw, _ch);
                bool rev = first.Reverse ^ sel;
                var fg = Brush(first.Color);
                if (rev) dc.FillRectangle(fg, rect);
                if (first.Underline) dc.FillRectangle(fg, new Rect(rect.X, rect.Bottom - Math.Max(1, _size / 18), rect.Width, Math.Max(1, _size / 18)));
                if (ink) dc.DrawText(Glyphs(run.ToString(), rev ? Black : fg), rect.TopLeft);
            }
        }
        DrawStatus(dc);
        if (_cursorOn || !IsFocused)
        {
            var cell = new Rect(_x0 + S.Col * _cw, _y0 + S.Row * _ch, _cw, _ch);
            var brush = Brush(Hue.White);
            if (!IsFocused) dc.DrawRectangle(new Pen(brush), cell.Deflate(0.5));
            else if (S.InsertMode) dc.FillRectangle(brush, new Rect(cell.X, cell.Y + _ch / 2, _cw, _ch / 2));
            else
            {
                dc.FillRectangle(brush, cell);
                char ch = Shown(S.At(S.Row, S.Col).Ch);
                if (ch != ' ') dc.DrawText(Glyphs(ch.ToString(), Black), cell.TopLeft);
            }
        }
    }

    static char Shown(char c) => c switch { '\0' => ' ', '\t' => '»', _ when char.IsControl(c) || char.IsSurrogate(c) => '.', '\u00a0' => ' ', _ => c };

    void DrawStatus(DrawingContext dc)
    {
        double y = _y0 + S.Rows * _ch + _ch * 0.15;
        var b = Brush(Hue.Blue);
        dc.FillRectangle(b, new Rect(_x0, y, S.Cols * _cw, 1));
        y += _ch * 0.1;
        void At(int col, string t, Hue h) => dc.DrawText(Glyphs(t, Brush(h)), new Point(_x0 + col * _cw, y));
        At(1, "4B", Hue.Turquoise);
        if (S.Inhibit != "") At(8, S.Inhibit, Hue.White);
        else if (Notice != "") At(8, Notice, Hue.Yellow);
        if (S.InsertMode) At(S.Cols - 22, "^", Hue.White);
        At(S.Cols - 8, $"{S.Row + 1:D3}/{S.Col + 1:D3}", Hue.Turquoise);
    }

    bool Selected(int r, int c)
    {
        if (_anchor is not { } a || _head is not { } h || a == h) return false;
        return r >= Math.Min(a.R, h.R) && r <= Math.Max(a.R, h.R) && c >= Math.Min(a.C, h.C) && c <= Math.Max(a.C, h.C);
    }

    void Changed() { _cursorOn = true; _blink.Stop(); _blink.Start(); StateChanged?.Invoke(); InvalidateVisual(); }
    void Send(Aid a) { Notice = ""; _anchor = _head = null; _host.Send(a); Changed(); }

    // ---------------------------------------------------------------- input

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (string.IsNullOrEmpty(e.Text)) return;
        _anchor = _head = null; Notice = "";
        foreach (char ch in e.Text) if (!char.IsControl(ch)) S.Type(ch);
        e.Handled = true; Changed();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Key(e)) { e.Handled = true; Changed(); }
    }

    bool Key(KeyEventArgs e)
    {
        bool shift = e.KeyModifiers == KeyModifiers.Shift;
        bool cmd = e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta;
        if (e.Key is >= Avalonia.Input.Key.F1 and <= Avalonia.Input.Key.F12 && (e.KeyModifiers == KeyModifiers.None || shift))
        { Send(_host.PfKey(e.Key - Avalonia.Input.Key.F1 + 1, shift)); return true; }
        if (e.Key == Avalonia.Input.Key.K && e.KeyModifiers == KeyModifiers.Alt)
        { _host.SetPfShift(_host.PfShift == PfShift.Off ? PfShift.Once : PfShift.Off); return true; }
        if (e.Key == Avalonia.Input.Key.K && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Alt))
        { _host.SetPfShift(_host.PfShift == PfShift.Lock ? PfShift.Off : PfShift.Lock); return true; }
        if (cmd)
        {
            switch (e.Key)
            {
                case Avalonia.Input.Key.S: Run("SAVE"); return true;
                case Avalonia.Input.Key.Z: Run("UNDO"); return true;
                case Avalonia.Input.Key.Y: Run("REDO"); return true;
                case Avalonia.Input.Key.C: Copy(); return true;
                case Avalonia.Input.Key.V: _ = Paste(); return true;
                case Avalonia.Input.Key.O: _ = OpenDialog(); return true;
                case Avalonia.Input.Key.Delete: S.EraseEof(); return true;
                case Avalonia.Input.Key.Home: S.Home(); return true;
                case Avalonia.Input.Key.I when OperatingSystem.IsMacOS(): S.InsertMode = !S.InsertMode; return true;      // no Insert key there
            }
            return false;
        }
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return false;
        switch (e.Key)
        {
            case Avalonia.Input.Key.Enter: if (shift) S.NewLine(); else Send(Aid.Enter); return true;
            case Avalonia.Input.Key.Tab: if (shift) S.BackTab(); else S.Tab(); return true;
            case Avalonia.Input.Key.Left: S.Move(0, -1); return true;
            case Avalonia.Input.Key.Right: S.Move(0, 1); return true;
            case Avalonia.Input.Key.Up: S.Move(-1, 0); return true;
            case Avalonia.Input.Key.Down: S.Move(1, 0); return true;
            case Avalonia.Input.Key.Home: S.Home(); return true;
            case Avalonia.Input.Key.End: S.EndOfField(); return true;
            case Avalonia.Input.Key.Delete: S.Delete(); return true;
            case Avalonia.Input.Key.Back: S.Backspace(); return true;
            case Avalonia.Input.Key.Insert: S.InsertMode = !S.InsertMode; return true;
            case Avalonia.Input.Key.Escape: S.Inhibit = ""; Notice = ""; _anchor = _head = null; return true;
            case Avalonia.Input.Key.PageUp: Page(true); return true;
            case Avalonia.Input.Key.PageDown: Page(false); return true;
        }
        return false;
    }

    void Page(bool up) { Notice = ""; _anchor = _head = null; _host.Page(up); Changed(); }
    void Run(string c) { Notice = ""; _host.Run(c); }

    void Copy()
    {
        if (_anchor is not { } a || _head is not { } h || a == h) { Notice = "Drag with the mouse to mark a block first"; return; }
        int c1 = Math.Min(a.C, h.C), c2 = Math.Max(a.C, h.C);
        var rows = new List<string>();
        for (int r = Math.Min(a.R, h.R); r <= Math.Max(a.R, h.R); r++)
            rows.Add(S.RowText(r).PadRight(S.Cols)[c1..(c2 + 1)].TrimEnd());
        _ = SetClipboard(string.Join(Environment.NewLine, rows));
        Notice = "Copied";
    }

    async Task Paste()
    {
        string? t = null;
        try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } c) t = await c.TryGetTextAsync(); }
        catch (Exception e) when (e is not OutOfMemoryException) { Notice = "System clipboard not available"; }
        if (string.IsNullOrEmpty(t)) { InvalidateVisual(); return; }
        if (_host.Active is EditorSession { View: false } e2 && S.Current is { Kind: FieldKind.Data }) { e2.PasteAtCursor(S, t); _host.Refresh(); }
        else S.TypeText(t.ReplaceLineEndings("\n").Split('\n')[0]);
        Changed();
    }

    async Task OpenDialog()
    {
        if (TopLevel.GetTopLevel(this) is not { } top) return;
        var picked = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Edit file", AllowMultiple = false });
        if (picked.FirstOrDefault()?.TryGetLocalPath() is not { } path) return;
        _host.Run("NOP");                        // keep anything typed but not yet sent
        try { _host.Open(path); } catch (CommandError e) { Notice = e.Message; }
        _host.Refresh(); Changed();
        Focus();
    }

    (int R, int C) CellAt(Point p) => (Math.Clamp((int)((p.Y - _y0) / _ch), 0, S.Rows - 1), Math.Clamp((int)((p.X - _x0) / _cw), 0, S.Cols - 1));

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var at = CellAt(e.GetPosition(this));
        var hot = _host.HotspotAt(at.R, at.C);
        if (hot.Key is { } key) { Send(key); return; }
        if (hot.Command is { } word) { _anchor = _head = null; Run(word); Changed(); return; }
        _anchor = at; _head = null;
        (S.Row, S.Col) = _anchor.Value;
        S.Inhibit = "";
        e.Pointer.Capture(this); Changed();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_anchor is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var at = CellAt(e.GetPosition(this));
        if (_head is null && at == _anchor) return;
        _head = at; InvalidateVisual();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        _wheel += e.Delta.Y;
        int n = (int)_wheel; _wheel -= n;
        if (n != 0 && _host.Active is EditorSession) { _anchor = _head = null; Run((n > 0 ? "UP " : "DOWN ") + Math.Abs(n) * 3); Changed(); }
        else if (n != 0) Page(n > 0);
        e.Handled = true;
    }
}
