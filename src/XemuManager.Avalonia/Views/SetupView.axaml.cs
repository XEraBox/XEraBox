using Avalonia.Controls;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class SetupView : UserControl
{
    public SetupView()
    {
        InitializeComponent();
        Loaded += (_, _) => (DataContext as SetupViewModel)?.Load();
    }
}
