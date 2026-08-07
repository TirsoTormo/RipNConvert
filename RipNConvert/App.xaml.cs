using System.Windows;
using RipNConvert.Core.Services;
using RipNConvert.Services;
using RipNConvert.ViewModels;
using RipNConvert.Views;
using Microsoft.Win32;

namespace RipNConvert;

public partial class App : Application
{
    private TrayIconService? _trayIconService;
    private Mutex? _singleInstanceMutex;
    private bool _singleInstanceLockReleased;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Two instances would race writing settings.json/history.json and stomp each other's changes.
        _singleInstanceMutex = new Mutex(initiallyOwned: true, "RipNConvert-SingleInstance-86B1F7B4-3B0F-4C7E-9F1A", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show("RipNConvert is already running.", "RipNConvert", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Logger.LogError("AppDomain.UnhandledException", args.ExceptionObject as Exception ?? new Exception(args.ExceptionObject?.ToString()));

        DispatcherUnhandledException += (_, args) =>
        {
            Logger.LogError("DispatcherUnhandledException", args.Exception);
            MessageBox.Show(
                $"Something went wrong and was logged:\n\n{args.Exception.Message}",
                "RipNConvert", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Logger.LogError("UnobservedTaskException", args.Exception);
            args.SetObserved();
        };

        UpdateService.CleanupOldExe();

        var downloadService = new DownloadService();
        var settingsService = new SettingsService();
        var updateService = new UpdateService();
        var historyService = new HistoryService();
        var queueService = new QueueService();
        var viewModel = new MainViewModel(downloadService, settingsService, updateService, historyService, queueService, PickFolder, PickMp4File, ReleaseSingleInstanceLock);

        _trayIconService = new TrayIconService();
        viewModel.JobCompleted += title => _trayIconService?.ShowCompletionNotification("RipNConvert", $"Finished: {title}");
        Exit += (_, _) =>
        {
            _trayIconService?.Dispose();
            ReleaseSingleInstanceLock();
        };

        var window = new MainWindow(viewModel);
        window.Show();
    }

    private void ReleaseSingleInstanceLock()
    {
        if (_singleInstanceLockReleased) return;
        _singleInstanceLockReleased = true;
        _singleInstanceMutex?.ReleaseMutex();
    }

    private static string? PickFolder()
    {
        var dialog = new OpenFolderDialog();
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    private static string? PickMp4File()
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Video files (*.mp4;*.mkv;*.webm;*.avi;*.mov;*.m4v)|*.mp4;*.mkv;*.webm;*.avi;*.mov;*.m4v",
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
