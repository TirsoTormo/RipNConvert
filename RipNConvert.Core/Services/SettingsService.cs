using System.Text.Json;
using RipNConvert.Core.Models;

namespace RipNConvert.Core.Services;

/// <summary>Persists app settings (destination folder, theme) between sessions.</summary>
public class SettingsService
{
    private readonly string _filePath;

    public SettingsService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RipNConvert", "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_filePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_filePath)) ?? new AppSettings();
        }
        catch
        {
            // corrupt or inaccessible file: fall back to defaults
        }
        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);

        // Write to a temp file then rename over the real one, so a crash/power-loss mid-write
        // can't leave settings.json half-written and corrupt.
        var tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(settings));
        File.Move(tempPath, _filePath, overwrite: true);
    }
}
