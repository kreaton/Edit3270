using System.ComponentModel;
using System.Diagnostics;
using Velopack;
using Velopack.Sources;

namespace Edit3270;

/// <summary>Downloads a newer version in the background and installs it once the app has closed.</summary>
static class Updater
{
    static UpdateManager? _manager;
    static Task _download = Task.CompletedTask;

    /// <summary>False when run from Visual Studio or a build folder: there is nothing to update then.</summary>
    public static bool IsInstalled => Manager(BuildInfo.RepoUrl).IsInstalled;

    static UpdateManager Manager(string releasesUrl) => new(new GithubSource(releasesUrl, accessToken: null, prerelease: false));

    /// <summary>Starts checking and downloading without waiting. Call after VelopackApp.Build().Run().</summary>
    public static void Start(string releasesUrl)
    {
        var manager = Manager(releasesUrl);
        if (!manager.IsInstalled) return;

        _manager = manager;
        _download = Task.Run(async () =>
        {
            try
            {
                if (await manager.CheckForUpdatesAsync() is { } update) await manager.DownloadUpdatesAsync(update);
            }
            catch (Exception)
            {
                // Offline or GitHub unreachable: the next start tries again
            }
        });
    }

    /// <summary>
    /// Call when the app has closed. Hands a finished download to Velopack's installer, which waits for this process to exit.
    /// Not while another copy is open, because the installer would close it: the last one to close installs,
    /// or else Velopack does at the next start. An unfinished download starts over at the next start.
    /// </summary>
    public static void InstallOnExit()
    {
        if (_manager == null || !_download.IsCompleted || IsAnotherCopyRunning()) return;

        try
        {
            if (_manager.UpdatePendingRestart is { } downloaded)
                _manager.WaitExitThenApplyUpdates(downloaded, silent: true, restart: false);
        }
        catch (Exception)
        {
            // Never stop the app from closing over an update
        }
    }

    /// <summary>
    /// True if another process runs from this same exe. Velopack closes every process in the install folder
    /// when it installs, without asking, so nothing may be installed then.
    /// </summary>
    public static bool IsAnotherCopyRunning()
    {
        using var self = Process.GetCurrentProcess();
        bool found = false;
        foreach (Process process in Process.GetProcessesByName(self.ProcessName))
        {
            using (process)
            {
                if (process.Id == self.Id) continue;
                try
                {
                    found |= string.Equals(process.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase);
                }
                catch (InvalidOperationException)
                {
                    // It has just closed.
                }
                catch (Win32Exception)
                {
                    found = true;      // no access (started as administrator): assume it is a copy
                }
            }
        }
        return found;
    }
}
