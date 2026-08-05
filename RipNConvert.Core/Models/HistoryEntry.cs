namespace RipNConvert.Core.Models;

/// <summary>A completed download/conversion, persisted across app restarts (unlike the in-memory Queue).</summary>
public record HistoryEntry(string Title, JobType Type, string? OutputFilePath, DateTime CompletedAtUtc)
{
    public string CompletedAtLocal => CompletedAtUtc.ToLocalTime().ToString("g");
}
