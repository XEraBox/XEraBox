using Avalonia.Controls;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        Loaded += (_, _) => (DataContext as SettingsViewModel)?.Load();
    }
}
