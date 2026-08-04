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

/// <summary>Un elemento de la cola de descargas/conversiones. Mutable y observable para poder enlazarlo directamente en la UI.</summary>
public partial class DownloadJob : ObservableObject
{
    public Guid Id { get; } = Guid.NewGuid();

    public required JobType Type { get; init; }

    /// <summary>URL de origen, para Mp4Download / Mp3Download.</summary>
    public string? Url { get; init; }

    /// <summary>Ruta del MP4 local, para LocalMp4ToMp3.</summary>
    public string? LocalFilePath { get; init; }

    /// <summary>Altura de vídeo deseada (2160/1440/1080/720/480). Null = mejor calidad disponible.</summary>
    public int? VideoHeight { get; init; }

    /// <summary>Bitrate de audio deseado en kbps (320/192/128).</summary>
    public int AudioBitrateKbps { get; init; } = 192;

    public required string DestinationFolder { get; init; }

    [ObservableProperty]
    private string displayTitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLabel))]
    [NotifyPropertyChangedFor(nameof(CanCancel))]
    private JobStatus status = JobStatus.Queued;

    /// <summary>Etiqueta de estado lista para mostrar en la UI, sin necesidad de un converter.</summary>
    public string StatusLabel => Status switch
    {
        JobStatus.Queued => "En cola",
        JobStatus.Running => "Descargando...",
        JobStatus.Completed => "Completado",
        JobStatus.Failed => "Error",
        JobStatus.Canceled => "Cancelado",
        _ => Status.ToString(),
    };

    /// <summary>Solo se puede cancelar/quitar mientras está en cola o en curso.</summary>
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
