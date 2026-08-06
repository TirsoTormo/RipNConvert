using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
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

public record RateLimitOption(long? BytesPerSecond, string Label)
{
    public override string ToString() => Label;
}

public record UiScaleOption(double Scale, string Label)
{
    public override string ToString() => Label;
}

public record ThemeOption(Controls.AppThemeMode Mode, string Label)
{
    public override string ToString() => Label;
}

public partial class PlaylistItemOption(int index, string title) : ObservableObject
{
    public int Index { get; } = index;
    public string Title { get; } = title;

    [ObservableProperty]
    private bool isSelected = true;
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
    private static readonly string[] AcceptedVideoExtensions = [".mp4", ".mkv", ".webm", ".avi", ".mov", ".m4v"];

    private readonly DownloadService _downloadService;
    private readonly SettingsService _settingsService;
    private readonly UpdateService _updateService;
    private readonly HistoryService _historyService;
    private readonly AppSettings _settings;
    private readonly Func<string?> _pickFolder;
    private readonly Func<string?> _pickMp4File;

    public ObservableCollection<DownloadJob> Queue { get; } = [];
    public ObservableCollection<HistoryEntry> History { get; } = [];
    public ObservableCollection<HistoryEntry> FilteredHistory { get; } = [];

    [ObservableProperty]
    private string historySearchText = "";

    partial void OnHistorySearchTextChanged(string value) => RefreshHistoryFilter();

    private void RefreshHistoryFilter()
    {
        var matches = string.IsNullOrWhiteSpace(HistorySearchText)
            ? History
            : History.Where(h => h.Title.Contains(HistorySearchText, StringComparison.OrdinalIgnoreCase));

        FilteredHistory.Clear();
        foreach (var entry in matches)
            FilteredHistory.Add(entry);
    }
    public int[] AvailableBitrates { get; } = [320, 192, 128];

    public RateLimitOption[] AvailableRateLimits { get; } =
    [
        new(null, "No limit"),
        new(1_000_000, "1 MB/s"),
        new(5_000_000, "5 MB/s"),
        new(10_000_000, "10 MB/s"),
    ];

    public UiScaleOption[] AvailableUiScales { get; } =
    [
        new(1.0, "Normal"),
        new(1.15, "Large"),
        new(1.3, "Extra large"),
    ];

    public ThemeOption[] AvailableThemes { get; } =
    [
        new(Controls.AppThemeMode.Dark, "Dark"),
        new(Controls.AppThemeMode.Light, "Light"),
        new(Controls.AppThemeMode.HighContrast, "High contrast"),
    ];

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
    [NotifyPropertyChangedFor(nameof(HasClipboardUrlSuggestion))]
    private string? clipboardUrlSuggestion;

    public bool HasClipboardUrlSuggestion => !string.IsNullOrWhiteSpace(ClipboardUrlSuggestion);

    /// <summary>Called when the window gets focus, so a URL just copied elsewhere can be offered.</summary>
    public void CheckClipboardForUrl(string? clipboardText)
    {
        clipboardText = clipboardText?.Trim();
        if (string.IsNullOrWhiteSpace(UrlInput)
            && !string.IsNullOrWhiteSpace(clipboardText)
            && (clipboardText.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || clipboardText.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            && clipboardText != ClipboardUrlSuggestion)
        {
            ClipboardUrlSuggestion = clipboardText;
        }
    }

    [RelayCommand]
    private void UseClipboardUrl()
    {
        if (ClipboardUrlSuggestion is null) return;
        UrlInput = ClipboardUrlSuggestion;
        ClipboardUrlSuggestion = null;
    }

    [RelayCommand]
    private void DismissClipboardUrl() => ClipboardUrlSuggestion = null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeCommand))]
    private bool isAnalyzing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVideo))]
    private VideoInfo? currentVideo;

    public bool HasVideo => CurrentVideo is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPlaylist))]
    private PlaylistInfo? currentPlaylist;

    public bool HasPlaylist => CurrentPlaylist is not null;

    public ObservableCollection<PlaylistItemOption> PlaylistItemOptions { get; } = [];

    [RelayCommand]
    private void SelectAllPlaylistItems()
    {
        foreach (var option in PlaylistItemOptions) option.IsSelected = true;
    }

    [RelayCommand]
    private void DeselectAllPlaylistItems()
    {
        foreach (var option in PlaylistItemOptions) option.IsSelected = false;
    }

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

    partial void OnSelectedBitrateChanged(int value)
    {
        _settings.AudioBitrateKbps = value;
        _settingsService.Save(_settings);
    }

    [ObservableProperty]
    private bool isMp3Mode;

    partial void OnIsMp3ModeChanged(bool value)
    {
        _settings.IsMp3Mode = value;
        _settingsService.Save(_settings);
    }

    [ObservableProperty]
    private bool embedSubtitles;

    [ObservableProperty]
    private string subtitleLanguages = "en";

    [ObservableProperty]
    private string trimStartText = "";

    [ObservableProperty]
    private string trimEndText = "";

    /// <summary>Accepts "mm:ss" or "hh:mm:ss". Blank or unparseable text means "not set".</summary>
    private static TimeSpan? ParseTrim(string text)
    {
        var parts = text.Trim().Split(':');
        return parts switch
        {
            [var m, var s] when int.TryParse(m, out var mm) && int.TryParse(s, out var ss) => new TimeSpan(0, mm, ss),
            [var h, var m, var s] when int.TryParse(h, out var hh) && int.TryParse(m, out var mm) && int.TryParse(s, out var ss) => new TimeSpan(hh, mm, ss),
            _ => null,
        };
    }

    [ObservableProperty]
    private UiScaleOption selectedUiScale = null!;

    public double UiScale => SelectedUiScale.Scale;

    partial void OnSelectedUiScaleChanged(UiScaleOption value)
    {
        _settings.UiScale = value.Scale;
        _settingsService.Save(_settings);
        OnPropertyChanged(nameof(UiScale));
    }

    [ObservableProperty]
    private ThemeOption selectedTheme = null!;

    partial void OnSelectedThemeChanged(ThemeOption value)
    {
        _settings.ThemeMode = value.Mode.ToString();
        _settingsService.Save(_settings);
        Controls.AppTheme.Apply(value.Mode);
    }

    [ObservableProperty]
    private bool autoCheckUpdates;

    partial void OnAutoCheckUpdatesChanged(bool value)
    {
        _settings.AutoCheckUpdates = value;
        _settingsService.Save(_settings);
    }

    [ObservableProperty]
    private RateLimitOption selectedRateLimit = null!;

    partial void OnSelectedRateLimitChanged(RateLimitOption value)
    {
        _settings.DownloadRateLimitBytesPerSecond = value.BytesPerSecond;
        _settingsService.Save(_settings);
        _downloadService.RateLimitBytesPerSecond = value.BytesPerSecond;
    }

    [ObservableProperty]
    private string outputFileTemplate = "%(title)s.%(ext)s";

    partial void OnOutputFileTemplateChanged(string value)
    {
        var template = string.IsNullOrWhiteSpace(value) ? "%(title)s.%(ext)s" : value;
        _settings.OutputFileTemplate = template;
        _settingsService.Save(_settings);
        _downloadService.OutputFileTemplate = template;
    }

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

    public string AppVersionLabel => Core.Services.AppVersion.Label;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvailableUpdate))]
    private UpdateInfo? availableUpdate;

    public bool HasAvailableUpdate => AvailableUpdate is not null;

    [ObservableProperty]
    private bool isUpdating;

    [ObservableProperty]
    private double updateProgressPercent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdateError))]
    private string? updateErrorMessage;

    public bool HasUpdateError => !string.IsNullOrWhiteSpace(UpdateErrorMessage);

    /// <summary>Raised with the job's title whenever a download/conversion finishes successfully.</summary>
    public event Action<string>? JobCompleted;

    [RelayCommand]
    private void NavigateTo(AppPage page) => CurrentPage = page;

    [RelayCommand]
    private void OpenUrl(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    public MainViewModel(DownloadService downloadService, SettingsService settingsService, UpdateService updateService, HistoryService historyService, Func<string?> pickFolder, Func<string?> pickMp4File)
    {
        _downloadService = downloadService;
        _settingsService = settingsService;
        _updateService = updateService;
        _historyService = historyService;
        _pickFolder = pickFolder;
        _pickMp4File = pickMp4File;

        _settings = _settingsService.Load();
        destinationFolder = string.IsNullOrWhiteSpace(_settings.DestinationFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
            : _settings.DestinationFolder;
        selectedBitrate = _settings.AudioBitrateKbps;
        isMp3Mode = _settings.IsMp3Mode;
        autoCheckUpdates = _settings.AutoCheckUpdates;
        selectedUiScale = AvailableUiScales.FirstOrDefault(o => Math.Abs(o.Scale - _settings.UiScale) < 0.001) ?? AvailableUiScales[0];
        selectedTheme = AvailableThemes.FirstOrDefault(o => o.Mode.ToString() == _settings.ThemeMode) ?? AvailableThemes[0];
        Controls.AppTheme.Apply(selectedTheme.Mode);
        selectedRateLimit = AvailableRateLimits.FirstOrDefault(o => o.BytesPerSecond == _settings.DownloadRateLimitBytesPerSecond) ?? AvailableRateLimits[0];
        _downloadService.RateLimitBytesPerSecond = selectedRateLimit.BytesPerSecond;
        outputFileTemplate = string.IsNullOrWhiteSpace(_settings.OutputFileTemplate) ? "%(title)s.%(ext)s" : _settings.OutputFileTemplate;
        _downloadService.OutputFileTemplate = outputFileTemplate;

        foreach (var entry in _historyService.Load())
            History.Add(entry);
        RefreshHistoryFilter();
    }

    public async Task InitializeAsync()
    {
        IsPreparingTools = true;
        try
        {
            var progress = new Progress<string>(s => PreparingStatus = s);
            var newLastToolUpdateUtc = await _downloadService.EnsureToolsAsync(
                _settings.LastToolUpdateUtc, progress, autoUpdate: _settings.AutoCheckUpdates);
            if (newLastToolUpdateUtc != _settings.LastToolUpdateUtc)
            {
                _settings.LastToolUpdateUtc = newLastToolUpdateUtc;
                _settingsService.Save(_settings);
            }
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

        if (_settings.AutoCheckUpdates)
            _ = CheckForUpdatesAsync();
    }

    [ObservableProperty]
    private bool isUpdatingTools;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasToolsUpdateStatus))]
    private string? toolsUpdateStatus;

    public bool HasToolsUpdateStatus => !string.IsNullOrWhiteSpace(ToolsUpdateStatus);

    [RelayCommand]
    private async Task UpdateToolsNowAsync()
    {
        IsUpdatingTools = true;
        try
        {
            var progress = new Progress<string>(s => ToolsUpdateStatus = s);
            if (await _downloadService.TryUpdateToolsAsync(progress))
            {
                _settings.LastToolUpdateUtc = DateTime.UtcNow;
                _settingsService.Save(_settings);
                ToolsUpdateStatus = "yt-dlp is up to date.";
            }
            else
            {
                ToolsUpdateStatus = "Couldn't update yt-dlp. Check your Internet connection.";
            }
        }
        finally
        {
            IsUpdatingTools = false;
        }
    }

    private async Task CheckForUpdatesAsync()
    {
        AvailableUpdate = await _updateService.CheckForUpdateAsync();
    }

    [RelayCommand]
    private async Task ApplyUpdateAsync()
    {
        if (AvailableUpdate is null) return;
        UpdateErrorMessage = null;

        if (!UpdateService.CanWriteToInstallDir())
        {
            Process.Start(new ProcessStartInfo(AvailableUpdate.ReleaseUrl) { UseShellExecute = true });
            return;
        }

        IsUpdating = true;
        try
        {
            var progress = new Progress<double>(p => UpdateProgressPercent = p);
            await _updateService.ApplyUpdateAsync(AvailableUpdate, progress);
            Application.Current.Shutdown();
        }
        catch (DownloadServiceException ex)
        {
            UpdateErrorMessage = ex.Message;
        }
        finally
        {
            IsUpdating = false;
        }
    }

    private bool CanAnalyze() => !string.IsNullOrWhiteSpace(UrlInput) && !IsAnalyzing && ToolsReady;

    [RelayCommand(CanExecute = nameof(CanAnalyze))]
    private async Task AnalyzeAsync()
    {
        var urls = UrlInput.Split(['\r', '\n', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(u => u.Contains("://"))
            .ToList();

        if (urls.Count > 1)
        {
            QueueBatch(urls);
            return;
        }

        IsAnalyzing = true;
        StatusMessage = null;
        CurrentVideo = null;
        CurrentPlaylist = null;
        PlaylistItemOptions.Clear();
        try
        {
            var result = await _downloadService.AnalyzeUrlAsync(urls.Count == 1 ? urls[0] : UrlInput.Trim());

            if (result.Playlist is { } playlist)
            {
                CurrentPlaylist = playlist;
                foreach (var entry in playlist.Entries)
                    PlaylistItemOptions.Add(new PlaylistItemOption(entry.Index, entry.Title));
                return;
            }

            var info = result.Video!;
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

    /// <summary>
    /// Queues several links at once without analyzing each one individually (best quality video,
    /// or the current bitrate for audio). ponytail: titles default to the URL until downloaded;
    /// fetching each title upfront would slow down queueing many links.
    /// </summary>
    private void QueueBatch(List<string> urls)
    {
        StatusMessage = null;
        var trimStart = ParseTrim(TrimStartText);
        var trimEnd = ParseTrim(TrimEndText);
        foreach (var url in urls)
        {
            var job = IsMp3Mode
                ? new DownloadJob { Type = JobType.Mp3Download, Url = url, AudioBitrateKbps = SelectedBitrate, DestinationFolder = DestinationFolder, DisplayTitle = url, TrimStart = trimStart, TrimEnd = trimEnd }
                : new DownloadJob { Type = JobType.Mp4Download, Url = url, VideoHeight = null, DestinationFolder = DestinationFolder, DisplayTitle = url, TrimStart = trimStart, TrimEnd = trimEnd, EmbedSubtitles = EmbedSubtitles, SubtitleLanguages = SubtitleLanguages };
            Queue.Add(job);
        }

        UrlInput = "";
        CurrentPage = AppPage.History;
        _ = ProcessQueueAsync();
    }

    [RelayCommand]
    private void AddToQueue()
    {
        if (CurrentPlaylist is { } playlist)
        {
            AddPlaylistToQueue(playlist);
            return;
        }

        if (CurrentVideo is null) return;

        var trimStart = ParseTrim(TrimStartText);
        var trimEnd = ParseTrim(TrimEndText);

        var job = IsMp3Mode
            ? new DownloadJob
            {
                Type = JobType.Mp3Download,
                Url = CurrentVideo.Url,
                AudioBitrateKbps = SelectedBitrate,
                DestinationFolder = DestinationFolder,
                DisplayTitle = CurrentVideo.Title,
                TrimStart = trimStart,
                TrimEnd = trimEnd,
            }
            : new DownloadJob
            {
                Type = JobType.Mp4Download,
                Url = CurrentVideo.Url,
                VideoHeight = SelectedResolution?.Height,
                DestinationFolder = DestinationFolder,
                DisplayTitle = CurrentVideo.Title,
                TrimStart = trimStart,
                TrimEnd = trimEnd,
                EmbedSubtitles = EmbedSubtitles,
                SubtitleLanguages = SubtitleLanguages,
            };

        Queue.Add(job);
        _ = ProcessQueueAsync();
    }

    /// <summary>
    /// Queues the selected playlist entries as a single job. ponytail: best-available quality only
    /// for now, no per-video resolution list - fetching per-format info for every playlist entry
    /// upfront would make analyzing a playlist much slower.
    /// </summary>
    private void AddPlaylistToQueue(PlaylistInfo playlist)
    {
        var selected = PlaylistItemOptions.Where(o => o.IsSelected).Select(o => o.Index).ToArray();
        if (selected.Length == 0) return;

        var trimStart = ParseTrim(TrimStartText);
        var trimEnd = ParseTrim(TrimEndText);

        var job = IsMp3Mode
            ? new DownloadJob
            {
                Type = JobType.Mp3Download,
                Url = playlist.Url,
                AudioBitrateKbps = SelectedBitrate,
                DestinationFolder = DestinationFolder,
                DisplayTitle = playlist.Title,
                PlaylistItems = selected,
                TrimStart = trimStart,
                TrimEnd = trimEnd,
            }
            : new DownloadJob
            {
                Type = JobType.Mp4Download,
                Url = playlist.Url,
                VideoHeight = null,
                DestinationFolder = DestinationFolder,
                DisplayTitle = playlist.Title,
                PlaylistItems = selected,
                TrimStart = trimStart,
                TrimEnd = trimEnd,
                EmbedSubtitles = EmbedSubtitles,
                SubtitleLanguages = SubtitleLanguages,
            };

        Queue.Add(job);
        CurrentPage = AppPage.History;
        _ = ProcessQueueAsync();
    }

    /// <summary>Adds a local video file (dropped onto the window, or picked from the Convert tab) to be converted to MP3.</summary>
    public void AddLocalFile(string filePath)
    {
        if (!AcceptedVideoExtensions.Contains(Path.GetExtension(filePath), StringComparer.OrdinalIgnoreCase)) return;

        var job = new DownloadJob
        {
            Type = JobType.LocalMp4ToMp3,
            LocalFilePath = filePath,
            AudioBitrateKbps = SelectedBitrate,
            DestinationFolder = DestinationFolder,
            DisplayTitle = Path.GetFileName(filePath),
            TrimStart = ParseTrim(TrimStartText),
            TrimEnd = ParseTrim(TrimEndText),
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

                    if (job.Status == JobStatus.Completed)
                    {
                        var entry = new HistoryEntry(job.DisplayTitle, job.Type, job.OutputFilePath, DateTime.UtcNow);
                        _historyService.Add(entry);
                        History.Insert(0, entry);
                        RefreshHistoryFilter();
                        JobCompleted?.Invoke(job.DisplayTitle);
                    }
                }
                catch (Exception) when (job.Status is JobStatus.Failed or JobStatus.Canceled or JobStatus.Paused)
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
    private void OpenFolder(DownloadJob job) => OpenPathInExplorer(job.OutputFilePath);

    [RelayCommand]
    private void OpenHistoryFolder(HistoryEntry entry) => OpenPathInExplorer(entry.OutputFilePath);

    /// <summary>Selects the file in Explorer, or just opens the folder if the path is a directory (playlist jobs).</summary>
    private static void OpenPathInExplorer(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        if (Directory.Exists(path))
            Process.Start("explorer.exe", $"\"{path}\"");
        else
            Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    [RelayCommand]
    private void CancelJob(DownloadJob job)
    {
        if (job.Status == JobStatus.Running)
            _downloadService.Cancel(job.Id);
        else if (job.Status is JobStatus.Queued or JobStatus.Paused)
            Queue.Remove(job);
    }

    [RelayCommand]
    private void PauseJob(DownloadJob job) => _downloadService.Pause(job);

    [RelayCommand]
    private void ResumeJob(DownloadJob job)
    {
        job.Status = JobStatus.Queued;
        _ = ProcessQueueAsync();
    }

    [RelayCommand]
    private void BrowseDestination()
    {
        var folder = _pickFolder();
        if (string.IsNullOrWhiteSpace(folder)) return;

        DestinationFolder = folder;
        _settings.DestinationFolder = folder;
        _settingsService.Save(_settings);
    }
}
