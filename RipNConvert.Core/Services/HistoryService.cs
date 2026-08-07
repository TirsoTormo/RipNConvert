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
        SaveAll(entries);
    }

    public void Remove(HistoryEntry entry)
    {
        var entries = Load();
        entries.Remove(entry);
        SaveAll(entries);
    }

    public void Clear() => SaveAll([]);

    private void SaveAll(List<HistoryEntry> entries)
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);

        // Write to a temp file then rename over the real one, so a crash/power-loss mid-write
        // can't leave history.json half-written and corrupt.
        var tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(entries));
        File.Move(tempPath, _filePath, overwrite: true);
    }
}
