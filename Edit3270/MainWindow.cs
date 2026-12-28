using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Edit3270.Core;

namespace Edit3270;

public sealed class MainWindow : Window
{
    readonly Host _host = new();
    readonly TerminalView _term;
    string? _warnedAbout;
    (Look Look, int Rows, int Cols) _saved;

    // The window follows the screen size, at the text size it had before
    double _textSize = TerminalView.TextSizeFor(new Size(960, 770), 32, 80);
    (int Rows, int Cols) _fittedTo;
    Size _fitted, _beforeFit;

    public MainWindow()
    {
        Title = "Edit 3270";
        Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Edit3270/Assets/app.ico")));
        MinWidth = 740; MinHeight = 400;
        // HeaderBar is the title bar. A Mac window keeps its own buttons, drawn on top of it.
        WindowDecorations = OperatingSystem.IsMacOS() ? WindowDecorations.Full : WindowDecorations.BorderOnly;
        ExtendClientAreaToDecorationsHint = true; ExtendClientAreaTitleBarHeightHint = HeaderBar.BarHeight;
        Background = Brushes.Black;
        var settings = Settings.Load(Settings.DefaultPath);
        _host.Look = Program.Look ?? settings.Look; _host.XeditDefault = Program.Xedit;
        Settings.Connect(Settings.DefaultPath, _host.IspfKeys, s => s.IspfKeys);
        Settings.Connect(Settings.DefaultPath, _host.XeditKeys, s => s.XeditKeys);
        string? problem = null;
        try { _host.SetModel(settings.Model); } catch (CommandError) { }        // edited by hand: keep the default
        if (Program.Model is { } m) try { _host.SetModel(m); } catch (CommandError e) { problem = e.Message; }
        _saved = Now;
        try { _host.Start(Program.Files, Program.ViewOnly); }
        catch (CommandError e) { problem = e.Message; _host.Refresh(); }
        _host.Exit = () => Dispatcher.UIThread.Post(Close);
        var term = _term = new TerminalView(_host);
        if (problem is not null) term.Notice = problem;
        var bar = new HeaderBar(_host, this);
        DockPanel.SetDock(bar, Dock.Top);
        var root = new DockPanel { Children = { bar, term } };
        root[!MarginProperty] = this[!OffScreenMarginProperty];      // a maximized window reaches past the edges of the screen
        Content = root;
        Fit();
        bar.Switched += () => { term.InvalidateVisual(); ScreenChanged(); };
        bar.About += ShowAbout;
        term.StateChanged += () =>
        {
            bar.Refresh();
            ScreenChanged();
            Title = _host.Active is EditorSession { FilePath: { } p } e ? $"{(e.Dirty ? "*" : "")}{Path.GetFileName(p)} - Edit 3270" : "Edit 3270";
        };
        Opened += (_, _) => { KeepOnScreen(ClientSize); term.Focus(); };
        // A size chosen while the window was maximized: fit once it is back to normal and has been laid out
        PropertyChanged += (_, e) =>
        {
            if (e.Property != WindowStateProperty) return;
            bool wasFullScreen = e.GetOldValue<WindowState>() == WindowState.FullScreen;
            Dispatcher.UIThread.Post(() => { if (wasFullScreen) KeepFit(); Fit(); }, DispatcherPriority.Background);
        };
        Closing += (_, e) =>
        {
            _host.Run("NOP");                    // count anything typed but not yet sent
            var dirty = _host.Ring.OfType<EditorSession>().Where(p => p.Dirty).ToList();
            string now = string.Join(",", dirty.Select(d => $"{d.FilePath}:{d.State}"));
            if (dirty.Count == 0 || now == _warnedAbout) return;
            e.Cancel = true; _warnedAbout = now;
            if (!_host.Active.Dirty) { _host.Open(dirty[0].FilePath!); _host.Refresh(); }
            term.Notice = "Unsaved changes - close window again to discard";
            term.InvalidateVisual();
        };
    }

    public async void ShowAbout()
    {
        if (OwnedWindows.Count > 0) return;      // the menu of a Mac still works while About is open
        await new AboutWindow(this).ShowDialog(this);
        _term.Focus();
    }

    (Look, int, int) Now => (_host.Look, _host.Screen.Rows, _host.Screen.Cols);

    /// <summary>
    /// Call when the title bar or a command may have changed the colors or the screen size. Saves only what changed,
    /// so an option on the command line counts for that run alone.
    /// </summary>
    void ScreenChanged()
    {
        if (Now == _saved) return;
        var (look, rows, cols) = _saved;
        _saved = Now;
        Settings.Update(Settings.DefaultPath, s =>
        {
            if (_saved.Look != look) s.Look = _saved.Look;
            if ((_saved.Rows, _saved.Cols) != (rows, cols)) s.Model = $"{_saved.Rows}x{_saved.Cols}";
        });
        Fit();
    }

    /// <summary>Makes the window fit the screen size, with the same text size unless that is too big for the monitor.</summary>
    void Fit()
    {
        var grid = (_host.Screen.Rows, _host.Screen.Cols);
        if (grid == _fittedTo || WindowState != WindowState.Normal) return;

        // Resized by hand since the last time: that text size is the one to keep
        var area = _term.Bounds.Size;
        if (area.Width > 0 && (Math.Abs(area.Width - _fitted.Width) > 2 || Math.Abs(area.Height - _fitted.Height) > 2))
            _textSize = TerminalView.TextSizeFor(area, _fittedTo.Rows, _fittedTo.Cols);

        var size = _textSize;
        if ((IsVisible ? Screens.ScreenFromWindow(this) : Screens.Primary) is { } monitor)
        {
            var room = monitor.WorkingArea.Size.ToSize(monitor.Scaling);
            size = Math.Min(size, TerminalView.TextSizeFor(new Size(room.Width - 4, room.Height - HeaderBar.BarHeight - 4), grid.Rows, grid.Cols));
        }
        area = TerminalView.AreaFor(size, grid.Rows, grid.Cols);
        _fittedTo = grid;
        _beforeFit = ClientSize;
        _fitted = new Size(Math.Max(area.Width, MinWidth), Math.Max(area.Height, MinHeight - HeaderBar.BarHeight));
        Width = _fitted.Width; Height = _fitted.Height + HeaderBar.BarHeight;
        if (IsVisible) KeepOnScreen(new Size(Width, Height));
    }

    /// <summary>macOS 26 leaves full screen with the size the window had before the last fit. This puts the fitted size back.</summary>
    void KeepFit()
    {
        if (!OperatingSystem.IsMacOS() || WindowState != WindowState.Normal) return;
        if (Math.Abs(ClientSize.Width - _beforeFit.Width) > 2 || Math.Abs(ClientSize.Height - _beforeFit.Height) > 2) return;
        Width = _fitted.Width; Height = _fitted.Height + HeaderBar.BarHeight;
    }

    /// <summary>Moves the window only as far as needed to show all of it.</summary>
    void KeepOnScreen(Size client)
    {
        if (WindowState != WindowState.Normal || Screens.ScreenFromWindow(this) is not { } monitor) return;
        var room = monitor.WorkingArea;
        // Windows counts an invisible border at the left and right as part of the window
        int border = (int)Math.Round(((FrameSize ?? ClientSize).Width - ClientSize.Width) * monitor.Scaling / 2);
        int x = Math.Max(room.X - border, Math.Min(Position.X, room.Right - border - (int)Math.Ceiling(client.Width * monitor.Scaling)));
        int y = Math.Max(room.Y, Math.Min(Position.Y, room.Bottom - 2 - (int)Math.Ceiling(client.Height * monitor.Scaling)));
        if (Position != new PixelPoint(x, y)) Position = new PixelPoint(x, y);
    }
}
