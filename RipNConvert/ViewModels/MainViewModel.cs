using System.Collections.ObjectModel;
using System.IO;
using RipNConvert.Core.Models;
using RipNConvert.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace RipNConvert.ViewModels;

public record ResolutionOption(int? Height, string Label)
{
    // The custom ComboBox template renders the selected item via SelectionBoxItem.ToString(), not DisplayMemberPath.
    public override string ToString() => Label;
}

public enum AppPage
{
    Download,
    Convert,
    History,
    Settings,
    About,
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
    private string preparingStatus = "Preparing...";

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
    [NotifyPropertyChangedFor(nameof(IsDownloadPage))]
    [NotifyPropertyChangedFor(nameof(IsConvertPage))]
    [NotifyPropertyChangedFor(nameof(IsHistoryPage))]
    [NotifyPropertyChangedFor(nameof(IsSettingsPage))]
    [NotifyPropertyChangedFor(nameof(IsAboutPage))]
    private AppPage currentPage = AppPage.Download;

    public bool IsDownloadPage => CurrentPage == AppPage.Download;
    public bool IsConvertPage => CurrentPage == AppPage.Convert;
    public bool IsHistoryPage => CurrentPage == AppPage.History;
    public bool IsSettingsPage => CurrentPage == AppPage.Settings;
    public bool IsAboutPage => CurrentPage == AppPage.About;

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

            var options = new ObservableCollection<ResolutionOption> { new(null, "Best available quality") };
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

    /// <summary>Adds a local MP4 (dropped onto the window, or picked from the Convert tab) to be converted to MP3.</summary>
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
                    // status and error message are already stored on the job; move on to the next one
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
