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
        Opened += async (_, _) => await PlaySplashAsync();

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
            GameHostControl.IdleChanged += idle => shell.GameHost.BarVisible = !idle;
            // The bar is a window of its own above the game, made while a game is shown in ours
            shell.GameHost.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName != nameof(GameHostViewModel.IsActive))
                    return;
                _bar?.End();
                _bar = null;
                if (shell.GameHost.IsActive)
                {
                    _bar = new Platform.GameBarWindow(this, GameHostControl, shell.GameHost);
                    _bar.Begin();
                }
            };
            shell.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(ShellViewModel.IsBigPicture))
                    WindowState = shell.IsBigPicture ? WindowState.FullScreen : WindowState.Normal;
            };
        };
    }

    private Platform.GameBarWindow? _bar;

    // The logo comes in, stays a moment, and the sheet fades to show the app. A tap skips it.
    private async Task PlaySplashAsync()
    {
        await Task.Delay(60);
        SplashLogo.Opacity = 1;
        SplashLogo.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("scale(1)");
        await Task.Delay(1500);
        Splash.Opacity = 0;
        SplashLogo.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("scale(1.12)");
        await Task.Delay(520);
        Splash.IsVisible = false;
    }
}
