using System.Windows;
using RipNConvert.Core.Services;
using RipNConvert.ViewModels;
using RipNConvert.Views;
using Microsoft.Win32;

namespace RipNConvert;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var downloadService = new DownloadService();
        var settingsService = new SettingsService();
        var viewModel = new MainViewModel(downloadService, settingsService, PickFolder, PickMp4File);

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
        var dialog = new OpenFileDialog { Filter = "Vídeos MP4 (*.mp4)|*.mp4" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
