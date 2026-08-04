using System.Collections.ObjectModel;
using System.IO;
using RipNConvert.Core.Models;
using RipNConvert.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace RipNConvert.ViewModels;

public record ResolutionOption(int? Height, string Label)
{
    // El ComboBox retro dibuja el elemento seleccionado con SelectionBoxItem.ToString(), no con DisplayMemberPath.
    public override string ToString() => Label;
}

public enum AppPage
{
    Descargar,
    Convertir,
    Historial,
    Configuracion,
    AcercaDe,
}

public partial class MainViewModel : ObservableObject
{
    private static readonly int[] CandidateResolutions = [2160, 1440, 1080, 720, 480];

    private readonly DownloadService _downloadService;
    private readonly SettingsService _settingsService;
    private readonly Func<string?> _pickFolder;
    private readonly Func<string?> _pickMp4File;

    public ObservableCollection<DownloadJob> Queue { get; } = [];
    public int[] AvailableBitrates { get; } = [320, 192, 128];

    [ObservableProperty]
    private bool isPreparingTools = true;

    [ObservableProperty]
    private string preparingStatus = "Preparando...";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeCommand))]
    private bool toolsReady;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeCommand))]
    private string urlInput = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeCommand))]
    private bool isAnalyzing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVideo))]
    private VideoInfo? currentVideo;

    public bool HasVideo => CurrentVideo is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? statusMessage;

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    [ObservableProperty]
    private ObservableCollection<ResolutionOption> availableResolutions = [];

    [ObservableProperty]
    private ResolutionOption? selectedResolution;

    [ObservableProperty]
    private int selectedBitrate = 192;

    [ObservableProperty]
    private bool isMp3Mode;

    [ObservableProperty]
    private string destinationFolder = "";

    [ObservableProperty]
    private bool isProcessingQueue;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedLocalFileName))]
    [NotifyCanExecuteChangedFor(nameof(ConvertLocalCommand))]
    private string? selectedLocalFilePath;

    public string SelectedLocalFileName => string.IsNullOrEmpty(SelectedLocalFilePath) ? "" : Path.GetFileName(SelectedLocalFilePath);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDescargarPage))]
    [NotifyPropertyChangedFor(nameof(IsConvertirPage))]
    [NotifyPropertyChangedFor(nameof(IsHistorialPage))]
    [NotifyPropertyChangedFor(nameof(IsConfiguracionPage))]
    [NotifyPropertyChangedFor(nameof(IsAcercaDePage))]
    private AppPage currentPage = AppPage.Descargar;

    public bool IsDescargarPage => CurrentPage == AppPage.Descargar;
    public bool IsConvertirPage => CurrentPage == AppPage.Convertir;
    public bool IsHistorialPage => CurrentPage == AppPage.Historial;
    public bool IsConfiguracionPage => CurrentPage == AppPage.Configuracion;
    public bool IsAcercaDePage => CurrentPage == AppPage.AcercaDe;

    [RelayCommand]
    private void NavigateTo(AppPage page) => CurrentPage = page;

    public MainViewModel(DownloadService downloadService, SettingsService settingsService, Func<string?> pickFolder, Func<string?> pickMp4File)
    {
        _downloadService = downloadService;
        _settingsService = settingsService;
        _pickFolder = pickFolder;
        _pickMp4File = pickMp4File;

        var settings = _settingsService.Load();
        destinationFolder = string.IsNullOrWhiteSpace(settings.DestinationFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            : settings.DestinationFolder;
    }

    public async Task InitializeAsync()
    {
        IsPreparingTools = true;
        try
        {
            var progress = new Progress<string>(s => PreparingStatus = s);
            await _downloadService.EnsureToolsAsync(progress);
            ToolsReady = _downloadService.ToolsReady;
        }
        catch (DownloadServiceException ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsPreparingTools = false;
        }
    }

    private bool CanAnalyze() => !string.IsNullOrWhiteSpace(UrlInput) && !IsAnalyzing && ToolsReady;

    [RelayCommand(CanExecute = nameof(CanAnalyze))]
    private async Task AnalyzeAsync()
    {
        IsAnalyzing = true;
        StatusMessage = null;
        CurrentVideo = null;
        try
        {
            var info = await _downloadService.GetVideoInfoAsync(UrlInput.Trim());
            CurrentVideo = info;

            var options = new ObservableCollection<ResolutionOption> { new(null, "Mejor calidad disponible") };
            foreach (var height in CandidateResolutions.Where(h => info.AvailableVideoHeights.Contains(h)))
                options.Add(new ResolutionOption(height, $"{height}p"));

            AvailableResolutions = options;
            SelectedResolution = options[0];
        }
        catch (DownloadServiceException ex)
        {
            StatusMessage = ex.Message;
        }
        finally
        {
            IsAnalyzing = false;
        }
    }

    [RelayCommand]
    private void AddToQueue()
    {
        if (CurrentVideo is null) return;

        var job = IsMp3Mode
            ? new DownloadJob
            {
                Type = JobType.Mp3Download,
                Url = CurrentVideo.Url,
                AudioBitrateKbps = SelectedBitrate,
                DestinationFolder = DestinationFolder,
                DisplayTitle = CurrentVideo.Title,
            }
            : new DownloadJob
            {
                Type = JobType.Mp4Download,
                Url = CurrentVideo.Url,
                VideoHeight = SelectedResolution?.Height,
                DestinationFolder = DestinationFolder,
                DisplayTitle = CurrentVideo.Title,
            };

        Queue.Add(job);
        _ = ProcessQueueAsync();
    }

    /// <summary>Añade un MP4 local (arrastrado sobre la ventana, o elegido en la pestaña Convertir) para convertirlo a MP3.</summary>
    public void AddLocalFile(string filePath)
    {
        if (!filePath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) return;

        var job = new DownloadJob
        {
            Type = JobType.LocalMp4ToMp3,
            LocalFilePath = filePath,
            AudioBitrateKbps = SelectedBitrate,
            DestinationFolder = DestinationFolder,
            DisplayTitle = Path.GetFileName(filePath),
        };
        Queue.Add(job);
        _ = ProcessQueueAsync();
    }

    [RelayCommand]
    private void BrowseLocalFile()
    {
        var file = _pickMp4File();
        if (string.IsNullOrWhiteSpace(file)) return;

        SelectedLocalFilePath = file;
    }

    private bool CanConvertLocal() => !string.IsNullOrWhiteSpace(SelectedLocalFilePath);

    [RelayCommand(CanExecute = nameof(CanConvertLocal))]
    private void ConvertLocal()
    {
        if (SelectedLocalFilePath is null) return;

        AddLocalFile(SelectedLocalFilePath);
        SelectedLocalFilePath = null;
    }

    private async Task ProcessQueueAsync()
    {
        if (IsProcessingQueue) return;
        IsProcessingQueue = true;
        try
        {
            while (Queue.FirstOrDefault(j => j.Status == JobStatus.Queued) is { } job)
            {
                try
                {
                    switch (job.Type)
                    {
                        case JobType.Mp4Download:
                            await _downloadService.DownloadVideoAsync(job);
                            break;
                        case JobType.Mp3Download:
                            await _downloadService.DownloadAudioAsync(job);
                            break;
                        case JobType.LocalMp4ToMp3:
                            await _downloadService.ConvertLocalFileToMp3Async(job);
                            break;
                    }
                }
                catch (Exception) when (job.Status is JobStatus.Failed or JobStatus.Canceled)
                {
                    // el estado y el mensaje de error ya han quedado guardados en el job; seguimos con el siguiente
                }
            }
        }
        finally
        {
            IsProcessingQueue = false;
        }
    }

    [RelayCommand]
    private void CancelJob(DownloadJob job)
    {
        if (job.Status == JobStatus.Running)
            _downloadService.Cancel(job.Id);
        else if (job.Status == JobStatus.Queued)
            Queue.Remove(job);
    }

    [RelayCommand]
    private void BrowseDestination()
    {
        var folder = _pickFolder();
        if (string.IsNullOrWhiteSpace(folder)) return;

        DestinationFolder = folder;
        _settingsService.Save(new AppSettings { DestinationFolder = folder });
    }
}
