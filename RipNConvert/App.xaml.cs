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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        UpdateService.CleanupOldExe();

        var downloadService = new DownloadService();
        var settingsService = new SettingsService();
        var updateService = new UpdateService();
        var historyService = new HistoryService();
        var viewModel = new MainViewModel(downloadService, settingsService, updateService, historyService, PickFolder, PickMp4File);

        _trayIconService = new TrayIconService();
        viewModel.JobCompleted += title => _trayIconService?.ShowCompletionNotification("RipNConvert", $"Finished: {title}");
        Exit += (_, _) => _trayIconService?.Dispose();

        var window = new MainWindow(viewModel);
        window.Show();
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
