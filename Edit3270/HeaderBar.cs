using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform;
using Avalonia.Styling;
using Edit3270.Core;

namespace Edit3270;

/// <summary>
/// Our own title bar: the colors and screen sizes, the open file, About and the window buttons on one bar.
/// On a Mac the system draws its own window buttons over the left end.
/// Nothing on it takes the keyboard focus, so typing always goes to the terminal.
/// </summary>
public sealed class HeaderBar : Grid
{
    /// <summary>On a Mac the height of a normal title bar, so its window buttons are in the middle of it.</summary>
    public static readonly double BarHeight = OperatingSystem.IsMacOS() ? 28 : 40;

    // Drawn here, because the icon fonts of Windows don't exist on Linux
    const string InfoIcon = "M 6.5,0.5 A 6,6 0 1 1 6.49,0.5 Z M 6.5,6 V 10 M 6.5,3 V 4",
        MinimizeIcon = "M 0,5.5 H 10", MaximizeIcon = "M 0.5,0.5 H 9.5 V 9.5 H 0.5 Z",
        RestoreIcon = "M 0.5,2.5 H 7.5 V 9.5 H 0.5 Z M 2.5,2.5 V 0.5 H 9.5 V 7.5 H 7.5", ShiftIcon = "M 6,0.5 L 11.5,6 H 8.5 V 10 H 3.5 V 6 H 0.5 Z", LockIcon = ShiftIcon + " M 3.5,12.5 H 8.5",
        CloseIcon = "M 0.5,0.5 L 9.5,9.5 M 9.5,0.5 L 0.5,9.5";

    static readonly IBrush Hover = B("#26FFFFFF"), Pressed = B("#40FFFFFF");
    readonly Host _host;
    readonly List<(RadioButton Button, Func<bool> IsOn)> _choices = [];
    readonly ToggleButton _shift;
    readonly TextBlock _title = new() { FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new(14, 0) };

    /// <summary>Raised after a click has changed the look or the size of the screen.</summary>
    public event Action? Switched;
    public event Action? About;

    static ImmutableSolidColorBrush B(string c) => new(Color.Parse(c));

    public HeaderBar(Host host, Window window)
    {
        _host = host;
        Height = BarHeight;
        ColumnDefinitions = new("Auto,Auto,Auto,Auto,*,Auto,Auto");
        Background = new ImmutableLinearGradientBrush(
            [new ImmutableGradientStop(0, Color.Parse("#14532D")), new ImmutableGradientStop(0.35, Color.Parse("#166048")), new ImmutableGradientStop(1, Color.Parse("#0E7490"))],
            startPoint: RelativePoint.TopLeft, endPoint: new RelativePoint(1, 0, RelativeUnit.Relative));
        Avalonia.Controls.Documents.TextElement.SetForeground(this, Brushes.White);
        Avalonia.Controls.Documents.TextElement.SetFontSize(this, 13);
        WindowDecorationProperties.SetElementRole(this, WindowDecorationsElementRole.TitleBar);   // drag, double-click and the window menu

        var icon = new Image { Source = new Bitmap(AssetLoader.Open(new Uri("avares://Edit3270/Assets/app-256.png"))), Width = 20, Height = 20, Margin = new(LeftEdge(window), 0, 8, 0) };
        RenderOptions.SetBitmapInterpolationMode(icon, BitmapInterpolationMode.HighQuality);
        Put(0, icon);
        Put(1, Group("",
            Choice("look", "Color", "Color terminal", () => host.Look == Look.Color, () => host.Look = Look.Color),
            Choice("look", "Green", "Green terminal", () => host.Look == Look.Green, () => host.Look = Look.Green),
            Choice("look", "Amber", "Amber terminal", () => host.Look == Look.Amber, () => host.Look = Look.Amber)));
        Put(2, Group("Model",
            Model(2, 24, 80), Model(3, 32, 80), Model(4, 43, 80), Model(5, 27, 132)));
        Put(3, _shift = Shift());
        Put(4, _title);
        Put(5, Tool(InfoIcon, "About Edit 3270", () => About?.Invoke()));

        if (OperatingSystem.IsMacOS())
            window.PropertyChanged += (_, e) => { if (e.Property == Window.WindowStateProperty) icon.Margin = new(LeftEdge(window), 0, 8, 0); };
        else
        {
            Button maximize = Caption(MaximizeIcon, "Maximize", () => window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
            Put(6, new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { Caption(MinimizeIcon, "Minimize", () => window.WindowState = WindowState.Minimized), maximize, Caption(CloseIcon, "Close", window.Close, close: true) }
            });
            window.PropertyChanged += (_, e) => { if (e.Property == Window.WindowStateProperty) ShowMaximize(maximize, window.WindowState == WindowState.Maximized); };
        }
        Refresh();
    }

    void Put(int column, Control c) { SetColumn(c, column); Children.Add(c); }

    /// <summary>Room for the close, minimize and zoom buttons of a Mac window, which are gone in full screen.</summary>
    static double LeftEdge(Window window) => OperatingSystem.IsMacOS() && window.WindowState != WindowState.FullScreen ? 80 : 12;

    static void ShowMaximize(Button button, bool maximized)
    {
        button.Content = Icon(maximized ? RestoreIcon : MaximizeIcon, 10);
        Label(button, maximized ? "Restore" : "Maximize");
    }

    /// <summary>Shows what is on now: the commands COLOR and MODEL change it too, and MODEL can set a size of its own.</summary>
    public void Refresh()
    {
        foreach (var (button, isOn) in _choices) button.IsChecked = isOn();
        ShowShift();
        var e = _host.Active as EditorSession;
        _title.Text = e is { FilePath: { } path } ? (e.Dirty ? "*" : "") + Path.GetFileName(path) : "";
        ToolTip.SetTip(_title, e?.FilePath);
    }

    /// <summary>Works like the shift key of a phone: for one key, then locked, then off.</summary>
    ToggleButton Shift()
    {
        var b = new ToggleButton { Padding = new(9, 5), Theme = Flat(typeof(ToggleButton), 6, Hover, Pressed) };
        Prepare(b, "");
        b.Click += (_, _) =>
        {
            _host.SetPfShift(_host.PfShift switch { PfShift.Off => PfShift.Once, PfShift.Once => PfShift.Lock, _ => PfShift.Off });
            Refresh(); Switched?.Invoke();
        };
        return b;
    }

    PfShift? _shiftShown;
    void ShowShift()
    {
        var now = _host.PfShift;
        _shift.IsChecked = now != PfShift.Off;      // a click has already changed it
        if (now == _shiftShown) return;
        _shiftShown = now;
        var arrow = Icon(now == PfShift.Lock ? LockIcon : ShiftIcon, 13);
        if (now == PfShift.Lock) arrow.Fill = Brushes.White;
        _shift.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 5,
            Children = { arrow, new TextBlock { Text = now == PfShift.Off ? "PF1-12" : "PF13-24", Width = 52 } }
        };
        Label(_shift, now switch
        {
            PfShift.Off => "F1 to F12 are PF1 to PF12. Click for PF13 to PF24 (Alt+K), twice to lock (Ctrl+Alt+K)",
            PfShift.Once => "The next function key is PF13 to PF24. Click to lock (Ctrl+Alt+K)",
            _ => "Locked: F1 to F12 are PF13 to PF24. Click to unlock (Ctrl+Alt+K)"
        });
    }

    static StackPanel Group(string label, params Control[] choices)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 16, 0) };
        if (label != "") p.Children.Add(new TextBlock { Text = label, Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 5, 0) });
        p.Children.AddRange(choices);
        return p;
    }

    RadioButton Model(int n, int rows, int cols) => Choice("model", n.ToString(), $"Model {n}: {rows} x {cols}",
        () => (_host.Screen.Rows, _host.Screen.Cols) == (rows, cols), () => _host.SwitchModel(n.ToString()));

    RadioButton Choice(string group, string text, string tip, Func<bool> isOn, Action turnOn)
    {
        var b = new RadioButton { GroupName = group, Content = text, Padding = new(9, 5), Margin = new(1, 0), Theme = Flat(typeof(RadioButton), 6, Hover, Pressed) };
        Prepare(b, tip);
        b.Click += (_, _) => { turnOn(); Refresh(); Switched?.Invoke(); };
        _choices.Add((b, isOn));
        return b;
    }

    static Avalonia.Controls.Shapes.Path Icon(string outline, double size) =>
        new() { Data = Geometry.Parse(outline), Stroke = Brushes.White, StrokeThickness = 1, Width = size, Height = size };

    static Button Tool(string icon, string tip, Action click)
    {
        var b = new Button { Content = Icon(icon, 13), Padding = new(10, 7), Margin = new(0, 0, 6, 0), Theme = Flat(typeof(Button), 6, Hover, Pressed) };
        Prepare(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    static Button Caption(string icon, string tip, Action click, bool close = false)
    {
        var b = new Button
        {
            Content = Icon(icon, 10), Width = 46, Height = BarHeight,
            Theme = Flat(typeof(Button), 0, close ? B("#E81123") : Hover, close ? B("#F1707A") : Pressed)
        };
        Prepare(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    static void Prepare(Button b, string tip)
    {
        b.Focusable = false;
        b.VerticalAlignment = VerticalAlignment.Center;
        b.Cursor = new Cursor(StandardCursorType.Arrow);
        WindowDecorationProperties.SetElementRole(b, WindowDecorationsElementRole.User);      // a click, not a drag of the window
        Label(b, tip);
    }

    static void Label(Button b, string tip) { ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip); }

    /// <summary>A button that is only its text until the mouse is over it or it is the chosen one.</summary>
    static ControlTheme Flat(Type type, double radius, IBrush hover, IBrush pressed)
    {
        static Style When(string state, IBrush background) =>
            new(x => x.Nesting().Class(state)) { Setters = { new Setter(TemplatedControl.BackgroundProperty, background) } };
        return new ControlTheme(type)
        {
            Setters =
            {
                new Setter(TemplatedControl.BackgroundProperty, Brushes.Transparent),
                new Setter(TemplatedControl.ForegroundProperty, Brushes.White),
                new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<Button>((b, scope) => new Border
                {
                    CornerRadius = new(radius),
                    [!Border.BackgroundProperty] = b[!TemplatedControl.BackgroundProperty],
                    [!Decorator.PaddingProperty] = b[!TemplatedControl.PaddingProperty],
                    Child = new ContentPresenter
                    {
                        Name = "PART_ContentPresenter",
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                        [!ContentPresenter.ContentProperty] = b[!ContentControl.ContentProperty],
                    }.RegisterInNameScope(scope)
                }))
            },
            Children = { When(":pointerover", hover), When(":checked", pressed), When(":pressed", pressed) }
        };
    }
}
