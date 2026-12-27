using System.Text.Json;
using System.Text.Json.Serialization;
using Edit3270.Core;

namespace Edit3270;

/// <summary>Remembered between runs, in %APPDATA%\Edit3270\settings.json, ~/.config/Edit3270 on Linux or ~/Library/Application Support/Edit3270 on a Mac.</summary>
public sealed class Settings
{
    // Not %LOCALAPPDATA%\Edit3270: that is the install folder, which uninstalling removes.
    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "Edit3270", "settings.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public Look Look { get; set; } = Look.Color;

    /// <summary>What the MODEL command takes: lines x characters.</summary>
    public string Model { get; set; } = "32x80";

    /// <summary>The saved settings, or the defaults if there are none or they can't be read.</summary>
    public static Settings Load(string path)
    {
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Json) ?? new();
            if (!Enum.IsDefined(s.Look)) s.Look = Look.Color;
            return s;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    /// <summary>Changes the saved settings. Reads them first, because another open copy may have changed something else.</summary>
    public static void Update(string path, Action<Settings> change)
    {
        var s = Load(path);
        change(s);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + "." + Environment.ProcessId + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(s, Json));
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* a choice that isn't remembered is no reason to stop */ }
    }
}
