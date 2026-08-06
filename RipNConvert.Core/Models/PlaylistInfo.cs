namespace RipNConvert.Core.Models;

public record PlaylistEntryInfo(int Index, string Title);

public class PlaylistInfo
{
    public required string Url { get; init; }
    public required string Title { get; init; }
    public required IReadOnlyList<PlaylistEntryInfo> Entries { get; init; }
}

/// <summary>Result of analyzing a URL: exactly one of Video/Playlist is set.</summary>
public record AnalyzeResult(VideoInfo? Video, PlaylistInfo? Playlist);
