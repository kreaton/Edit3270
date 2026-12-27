using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Simple;

namespace Edit3270;

public sealed class App : Application
{
    public override void Initialize()
    {
        Name = "Edit 3270";
        Styles.Add(new SimpleTheme());
        RequestedThemeVariant = ThemeVariant.Dark;

        // Only a Mac shows this menu. The system adds Hide and Quit to it.
        var about = new NativeMenuItem("About Edit 3270");
        about.Click += (_, _) => ((ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow as MainWindow)?.ShowAbout();
        NativeMenu.SetMenu(this, new NativeMenu { about });
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
