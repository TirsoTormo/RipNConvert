using System.Text.Json;
using RipNConvert.Core.Models;

namespace RipNConvert.Core.Services;

/// <summary>Persists the download queue between sessions, so queued/paused/failed jobs survive a restart.</summary>
public class QueueService
{
    private readonly string _filePath;

    public QueueService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RipNConvert", "queue.json");
    }

    public List<DownloadJob> Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return [];

            var jobs = JsonSerializer.Deserialize<List<DownloadJob>>(File.ReadAllText(_filePath)) ?? [];
            foreach (var job in jobs)
            {
                // A job can never legitimately be saved as "Running" (see Save) - if one shows up
                // that way, the process was killed mid-download; treat it as paused, not lost.
                if (job.Status == JobStatus.Running) job.Status = JobStatus.Paused;
            }
            return jobs;
        }
        catch
        {
            // corrupt or inaccessible file: fall back to an empty queue
            return [];
        }
    }

    public void Save(List<DownloadJob> jobs)
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);

        var tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(jobs));
        File.Move(tempPath, _filePath, overwrite: true);
    }
}
