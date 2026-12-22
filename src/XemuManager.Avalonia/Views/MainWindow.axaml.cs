using Avalonia.Controls;
using Avalonia.Input;
using XemuManager.Ui.Services;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Dialogs.Show = Dialog.ShowAsync;

        // Big Picture takes the whole screen; leaving it brings the window back as it was
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.F11 && DataContext is ShellViewModel shell)
            {
                shell.ToggleBigPicture();
                e.Handled = true;
            }
            else if (DataContext is ShellViewModel { IsBigPicture: true } && !e.Handled
                     && e.Key is Key.Left or Key.Right or Key.Enter or Key.F or Key.PageUp or Key.PageDown or Key.Escape)
            {
                BigPicture.HandleKey(e);
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (DataContext is not ShellViewModel shell)
                return;
            shell.GameHost.Attach += GameHostControl.Attach;
            shell.GameHost.Detach += GameHostControl.Detach;
            shell.GameHost.CloseRequested += GameHostControl.RequestClose;
            shell.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(ShellViewModel.IsBigPicture))
                    WindowState = shell.IsBigPicture ? WindowState.FullScreen : WindowState.Normal;
            };
        };
    }

    private void OnStopGame(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
        (DataContext as ShellViewModel)?.GameHost.Close();
}
