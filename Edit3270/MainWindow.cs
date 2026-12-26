using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Edit3270.Core;

namespace Edit3270;

public sealed class MainWindow : Window
{
    readonly Host _host = new();
    string? _warnedAbout;

    public MainWindow()
    {
        Title = "Edit 3270";
        Icon = new WindowIcon(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Edit3270/Assets/app.ico")));
        Width = 960; Height = 810; MinWidth = 640; MinHeight = 400;
        WindowDecorations = WindowDecorations.BorderOnly;        // HeaderBar is the title bar
        ExtendClientAreaToDecorationsHint = true; ExtendClientAreaTitleBarHeightHint = HeaderBar.BarHeight;
        Background = Brushes.Black;
        _host.Look = Program.Look; _host.XeditDefault = Program.Xedit;
        string? problem = null;
        if (Program.Model is { } m) try { _host.SetModel(m); } catch (CommandError e) { problem = e.Message; }
        try { _host.Start(Program.Files, Program.ViewOnly); }
        catch (CommandError e) { problem = e.Message; _host.Refresh(); }
        _host.Exit = () => Dispatcher.UIThread.Post(Close);
        var term = new TerminalView(_host);
        if (problem is not null) term.Notice = problem;
        var bar = new HeaderBar(_host, this);
        DockPanel.SetDock(bar, Dock.Top);
        var root = new DockPanel { Children = { bar, term } };
        root[!MarginProperty] = this[!OffScreenMarginProperty];      // a maximized window reaches past the edges of the screen
        Content = root;
        bar.Switched += term.InvalidateVisual;
        bar.About += async () => { await new AboutWindow(this).ShowDialog(this); term.Focus(); };
        term.StateChanged += () =>
        {
            bar.Refresh();
            Title = _host.Active is EditorSession { FilePath: { } p } e ? $"{(e.Dirty ? "*" : "")}{Path.GetFileName(p)} - Edit 3270" : "Edit 3270";
        };
        Opened += (_, _) => term.Focus();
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
}
