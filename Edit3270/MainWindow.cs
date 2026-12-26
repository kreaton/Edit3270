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
        Width = 960; Height = 770; MinWidth = 480; MinHeight = 360;
        Background = Brushes.Black;
        _host.Look = Program.Look; _host.XeditDefault = Program.Xedit;
        string? problem = null;
        if (Program.Model is { } m) try { _host.SetModel(m); } catch (CommandError e) { problem = e.Message; }
        try { _host.Start(Program.Files, Program.ViewOnly); }
        catch (CommandError e) { problem = e.Message; _host.Refresh(); }
        _host.Exit = () => Dispatcher.UIThread.Post(Close);
        var term = new TerminalView(_host);
        if (problem is not null) term.Notice = problem;
        Content = term;
        term.StateChanged += () =>
            Title = _host.Active is EditorSession { FilePath: { } p } e ? $"{(e.Dirty ? "*" : "")}{Path.GetFileName(p)} - Edit 3270" : "Edit 3270";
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
