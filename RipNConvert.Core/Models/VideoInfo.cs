namespace RipNConvert.Core.Models;

public class VideoInfo
{
    public required string Url { get; init; }
    public required string Title { get; init; }
    public TimeSpan Duration { get; init; }
    public string? ThumbnailUrl { get; init; }

    /// <summary>Video heights actually available (e.g. 2160, 1080, 720), from highest to lowest.</summary>
    public IReadOnlyList<int> AvailableVideoHeights { get; init; } = Array.Empty<int>();
}
