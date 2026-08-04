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

    /// <summary>Desired audio bitrate in kbps (320/192/128).</summary>
    public int AudioBitrateKbps { get; init; } = 192;

    public required string DestinationFolder { get; init; }

    [ObservableProperty]
    private string displayTitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel))]
    [NotifyPropertyChangedFor(nameof(CanCancel))]
    private JobStatus status = JobStatus.Queued;

    /// <summary>Status label ready to show in the UI, no converter needed.</summary>
    public string StatusLabel => Status switch
    {
        JobStatus.Queued => "Queued",
        JobStatus.Running => "Downloading...",
        JobStatus.Completed => "Completed",
        JobStatus.Failed => "Error",
        JobStatus.Canceled => "Canceled",
        _ => Status.ToString(),
    };

    /// <summary>Can only be canceled/removed while queued or running.</summary>
    public bool CanCancel => Status is JobStatus.Queued or JobStatus.Running;

    [ObservableProperty]
    private double progressPercent;

    [ObservableProperty]
    private string? speed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EtaLabel))]
    private TimeSpan? eta;

    public string? EtaLabel => Eta?.ToString(@"mm\:ss");

    [ObservableProperty]
    private string? outputFilePath;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
}
