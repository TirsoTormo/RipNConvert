namespace RipNConvert.Core.Models;

public class VideoInfo
{
    public required string Url { get; init; }
    public required string Title { get; init; }
    public TimeSpan Duration { get; init; }
    public string? ThumbnailUrl { get; init; }

    /// <summary>Alturas de vídeo realmente disponibles (p.ej. 2160, 1080, 720), de mayor a menor.</summary>
    public IReadOnlyList<int> AvailableVideoHeights { get; init; } = Array.Empty<int>();
}
