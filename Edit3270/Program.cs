using Avalonia;
using Edit3270.Core;
using Velopack;

namespace Edit3270;

static class Program
{
    public static List<string> Files { get; } = [];
    public static bool ViewOnly, Xedit;
    public static Look? Look;
    public static string? Model;

    [STAThread]
    public static int Main(string[] args)
    {
        // Must be the first thing to run: handles Velopack's install/update/uninstall hooks and may exit the process.
        // It installs an update that was downloaded earlier, but not while another copy is open: that would close it.
        VelopackApp.Build()
            .SetAutoApplyOnStartup(!Updater.IsAnotherCopyRunning())
            .Run();

        // The Start menu shortcut starts the app in its install folder. That is no place to list files,
        // and staying there would block updates, which rename the folder.
        if (Path.GetFullPath(Environment.CurrentDirectory).StartsWith(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))!, StringComparison.OrdinalIgnoreCase) && Updater.IsInstalled)
            Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        // Finder and the Dock start an app in the root folder
        if (OperatingSystem.IsMacOS() && Environment.CurrentDirectory == "/")
            Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--view": ViewOnly = true; break;
                case "--xedit": Xedit = true; break;
                case "--color": Look = Core.Look.Color; break;
                case "--green": Look = Core.Look.Green; break;
                case "--amber": Look = Core.Look.Amber; break;
                case "--model" when i + 1 < args.Length: Model = args[++i]; break;
                case "--help" or "-h":
                    Console.WriteLine("edit3270 [--xedit] [--view] [--color|--green|--amber] [--model 2|3|4|5] [file ... | folder]"); return 0;
                default: Files.Add(args[i]); break;
            }
        }
        Updater.Start(BuildInfo.RepoUrl);
        int result = AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime([]);
        Updater.InstallOnExit();      // a downloaded update is installed after the app has closed
        return result;
    }
}
