using System.ComponentModel;
using System.Windows;
using RipNConvert.Core.Models;
using RipNConvert.ViewModels;

namespace RipNConvert.Views;

public partial class MainWindow : Window
{
    // Design-time size at UiScale = 1.0 (matches this file's Width/Height attributes).
    private const double BaseWidth = 820;
    private const double BaseHeight = 780;

    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.InitializeAsync();

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ApplyUiScale();

        Activated += (_, _) =>
        {
            if (Clipboard.ContainsText())
                _viewModel.CheckClipboardForUrl(Clipboard.GetText());
        };

        // Minimizing hides to the tray icon instead of just sitting in the taskbar - otherwise
        // the tray icon (with its own Show/Exit menu) would serve no purpose.
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) Hide();
        };

        Closing += OnWindowClosing;
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_viewModel.Queue.Any(j => j.Status == JobStatus.Running)) return;

        var result = MessageBox.Show(
            "Downloads are still in progress. Exit anyway?",
            "RipNConvert", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) e.Cancel = true;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.UiScale)) ApplyUiScale();
    }

    private void ApplyUiScale()
    {
        // Clamp to the work area so "Extra large" can't ask for a window taller than a small
        // laptop screen (e.g. 1366x768) has room for.
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(BaseWidth * _viewModel.UiScale, workArea.Width);
        Height = Math.Min(BaseHeight * _viewModel.UiScale, workArea.Height);
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void OnCloseClick(object sender, RoutedEventArgs e) => SystemCommands.CloseWindow(this);

    private void OnWindowDrop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

        foreach (var path in (string[])e.Data.GetData(DataFormats.FileDrop)!)
            _viewModel.AddLocalFile(path);
    }
}
