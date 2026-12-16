using XemuManager.Desktop.ViewModels;

namespace XemuManager.Desktop.Views;

public partial class LibraryPage : ContentPage
{
    private readonly LibraryViewModel _viewModel;

    public LibraryPage(LibraryViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.AppearAsync();
    }

    // هر چند تا کارت که توی عرض جا بشه، همون‌قدر ستون
    private void OnGamesSizeChanged(object? sender, EventArgs e)
    {
        const double Card = 160, Gap = 36;
        if (sender is VisualElement { Width: > 0 } list)
            GamesLayout.Span = Math.Max(1, (int)((list.Width + Gap) / (Card + Gap)));
    }
}
