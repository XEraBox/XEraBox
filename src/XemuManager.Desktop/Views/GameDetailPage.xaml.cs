using XemuManager.Desktop.ViewModels;

namespace XemuManager.Desktop.Views;

public partial class GameDetailPage : ContentPage
{
    private readonly GameDetailViewModel _viewModel;

    public GameDetailPage(GameDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.ShowStats();
    }
}
