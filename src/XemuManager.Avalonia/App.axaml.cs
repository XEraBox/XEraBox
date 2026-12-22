using System.Globalization;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using XemuManager.Core.Input;
using XemuManager.Core;
using XemuManager.Core.Localization;
using XemuManager.Core.Platform;
using XemuManager.Ui.Services;
using XemuManager.Ui.ViewModels;
using XemuManager.Ui.Views;

namespace XemuManager.Ui;

public partial class App : Application
{
    // With --setup the first-run screens can be seen again
    private static readonly bool ShowSetup =
        AppPaths.NeedsSetup || Environment.GetCommandLineArgs().Contains("--setup");

    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    private PadMenuDriver? _padDriver;   // kept so the timer keeps running

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Services = Startup.Build();

            // The first time we don't know where the data is, so nothing is read or written
            if (ShowSetup)
            {
                Loc.Use(CultureInfo.CurrentUICulture.Name);
                ThemeService.Apply(0, save: false);
            }
            else
            {
                AppLanguage.LoadSaved();
                ThemeService.Apply(ThemeService.Saved);
            }

            var shell = Services.GetRequiredService<ShellViewModel>();
            shell.Start(ShowSetup);
            desktop.MainWindow = new MainWindow { DataContext = shell };

            // Find the controllers now, so they are ready when a game's settings open
            if (Environment.GetEnvironmentVariable("XEMU_NOSDL") is null) desktop.MainWindow.Opened += (_, _) =>
                Task.Run(() => Services.GetRequiredService<IControllerList>().Connected());

            // Signed in to a cloud? Fetch what other computers changed while the app was closed
            desktop.MainWindow.Opened += (_, _) =>
            {
                var cloud = Services.GetRequiredService<CloudSyncViewModel>();
                cloud.Attach(Services.GetRequiredService<LibraryViewModel>());
                _ = cloud.SyncAsync();
            };

            // A pad moves around the menus, and its Guide button opens Big Picture
            _padDriver = new PadMenuDriver(Services.GetRequiredService<IPadInput>(), desktop.MainWindow, shell);

            Dev.Run(desktop.MainWindow, Services);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
