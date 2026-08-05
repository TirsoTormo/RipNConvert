using System.ComponentModel;
using System.Windows;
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
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.UiScale)) ApplyUiScale();
    }

    private void ApplyUiScale()
    {
        Width = BaseWidth * _viewModel.UiScale;
        Height = BaseHeight * _viewModel.UiScale;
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
