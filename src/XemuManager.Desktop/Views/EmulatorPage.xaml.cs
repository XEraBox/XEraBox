using XemuManager.Desktop.ViewModels;

namespace XemuManager.Desktop.Views;

public partial class EmulatorPage : ContentPage
{
    private readonly EmulatorViewModel _viewModel;

    public EmulatorPage(EmulatorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
