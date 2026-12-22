using Avalonia.Controls;
using Avalonia.Input;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class WelcomeView : UserControl
{
    public WelcomeView() => InitializeComponent();

    private void OnPortableTapped(object? sender, TappedEventArgs e) =>
        (DataContext as WelcomeViewModel)?.ChoosePortableCommand.Execute(null);

    private void OnNormalTapped(object? sender, TappedEventArgs e) =>
        (DataContext as WelcomeViewModel)?.ChooseNormalCommand.Execute(null);
}
