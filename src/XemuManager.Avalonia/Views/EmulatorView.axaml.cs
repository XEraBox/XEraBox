using Avalonia.Controls;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class EmulatorView : UserControl
{
    public EmulatorView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is EmulatorViewModel viewModel)
                await viewModel.LoadAsync();
        };
    }
}
