using System.Text.Json;
using RipNConvert.Core.Models;

namespace RipNConvert.Core.Services;

/// <summary>Persists the list of completed downloads/conversions between sessions, newest first.</summary>
public class HistoryService
{
    private const int MaxEntries = 100;
    private readonly string _filePath;

    public HistoryService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RipNConvert", "history.json");
    }

    public List<HistoryEntry> Load()
    {
        try
        {
            if (File.Exists(_filePath))
                return JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(_filePath)) ?? [];
        }
        catch
        {
            // corrupt or inaccessible file: fall back to an empty history
        }
        return [];
    }

    public void Add(HistoryEntry entry)
    {
        var entries = Load();
        entries.Insert(0, entry);
        if (entries.Count > MaxEntries)
            entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);

        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(entries));
    }
}
