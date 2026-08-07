using CommunityToolkit.Mvvm.ComponentModel;

namespace RipNConvert.Core.Models;

public enum JobType
{
    Mp4Download,
    Mp3Download,
    LocalMp4ToMp3,
}

public enum JobStatus
{
    Queued,
    Running,
    Paused,
    Completed,
    Failed,
    Canceled,
}

/// <summary>An item in the download/conversion queue. Mutable and observable so it can bind directly to the UI.</summary>
public partial class DownloadJob : ObservableObject
{
    public Guid Id { get; } = Guid.NewGuid();

    public required JobType Type { get; init; }

    /// <summary>Source URL, for Mp4Download / Mp3Download.</summary>
    public string? Url { get; init; }

    /// <summary>Path of the local MP4, for LocalMp4ToMp3.</summary>
    public string? LocalFilePath { get; init; }

    /// <summary>Desired video height (2160/1440/1080/720/480). Null = best available quality.</summary>
    public int? VideoHeight { get; init; }

    /// <summary>1-based playlist entry indices to download. Null = not a playlist job.</summary>
    public int[]? PlaylistItems { get; init; }

    /// <summary>Desired audio bitrate in kbps (320/192/128).</summary>
    public int AudioBitrateKbps { get; init; } = 192;

    /// <summary>Embed subtitles when downloading video, if the source has any (Mp4Download only).</summary>
    public bool EmbedSubtitles { get; init; }

    /// <summary>Subtitle language code(s) to embed, e.g. "en" or "en,es". Only used when EmbedSubtitles is true.</summary>
    public string SubtitleLanguages { get; init; } = "en";

    /// <summary>Trim range: only this portion of the source is downloaded/converted. Null start/end = from the beginning / to the end.</summary>
    public TimeSpan? TrimStart { get; init; }
    public TimeSpan? TrimEnd { get; init; }

    public required string DestinationFolder { get; init; }

    [ObservableProperty]
    private string displayTitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel))]
    [NotifyPropertyChangedFor(nameof(CanCancel))]
    [NotifyPropertyChangedFor(nameof(CanPause))]
    [NotifyPropertyChangedFor(nameof(CanResume))]
    [NotifyPropertyChangedFor(nameof(CanRetry))]
    private JobStatus status = JobStatus.Queued;

    /// <summary>Status label ready to show in the UI, no converter needed.</summary>
    public string StatusLabel => Status switch
    {
        JobStatus.Queued => "Queued",
        JobStatus.Running => "Downloading...",
        JobStatus.Paused => "Paused",
        JobStatus.Completed => "Completed",
        JobStatus.Failed => "Error",
        JobStatus.Canceled => "Canceled",
        _ => Status.ToString(),
    };

    /// <summary>Can be canceled/removed while queued, running, paused, or dismissed after failing.</summary>
    public bool CanCancel => Status is JobStatus.Queued or JobStatus.Running or JobStatus.Paused or JobStatus.Failed;

    /// <summary>Pausing only makes sense for yt-dlp downloads: it resumes from the partial file, unlike a local ffmpeg conversion.</summary>
    public bool CanPause => Status == JobStatus.Running && Type != JobType.LocalMp4ToMp3;

    public bool CanResume => Status == JobStatus.Paused;

    public bool CanRetry => Status == JobStatus.Failed;

    /// <summary>Set by DownloadService.Pause right before canceling, so the cancellation handler knows to pause instead of cancel.</summary>
    public bool PauseRequested { get; set; }

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string? speed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EtaLabel))]
    private TimeSpan? eta;

    public string? EtaLabel => Eta?.ToString(@"mm\:ss");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOutputFile))]
    private string? outputFilePath;

    public bool HasOutputFile => !string.IsNullOrWhiteSpace(OutputFilePath);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
}
