using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using XemuManager.Core;
using XemuManager.Core.DownloadManager.Downloader;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.DownloadManager.ReleaseManager;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Input;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Platform;
using XemuManager.Ui.Services;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui;

/// <summary>Builds everything the app needs (dependency injection).</summary>
public static class Startup
{
    public static IServiceProvider Build()
    {
        var configuration = new ConfigurationBuilder();
        // appsettings.json embedded in the app: release info and defaults
        if (Assembly.GetExecutingAssembly().GetManifestResourceStream("XemuManager.Ui.appsettings.json") is { } json)
            configuration.AddJsonStream(json);
        var config = configuration.Build();

        var services = new ServiceCollection();
        services.Configure<XemuOptions>(config.GetSection(XemuOptions.SectionName));
        // Runs later (the first time anyone needs the xemu settings), when the data folder is known
        services.PostConfigure<XemuOptions>(options =>
        {
            new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(AppPaths.Data, "settings.json"), optional: true)
                .Build()
                .GetSection(XemuOptions.SectionName)
                .Bind(options);
            XemuLocation.ApplySaved(options);
        });

        services.AddSingleton<XemuLocation>();
        services.AddSingleton<SdlControllerList>();
        services.AddSingleton<IControllerList>(p => p.GetRequiredService<SdlControllerList>());
        services.AddSingleton<IPadInput>(p => p.GetRequiredService<SdlControllerList>());
        services.AddHttpClient<IGitHubReleaseManager, GitHubReleaseManager>();
        services.AddHttpClient<IFileDownloader, FileDownloader>();
        services.AddHttpClient<CoverStore>();
        services.AddHttpClient<X360Names>();
        services.AddTransient<IDownloader, Downloader>();
        services.AddTransient<XemuInstaller>();
        services.AddTransient<XemuLauncher>();
        services.AddSingleton<XeniaLauncher>();
        services.AddTransient<XeniaInstaller>();
        services.AddTransient<XemuConfig>();
        // One for the whole app: it must know whether a game is running right now
        services.AddSingleton<GameRunner>();
        services.AddTransient<GameProfileStore>();
        services.AddTransient<GamePlayer>();
        services.AddTransient<UpdateCheck>();
        services.AddTransient<AppUpdater>();
        services.AddSingleton<AppUpdateViewModel>();

        // One database for the whole app
        services.AddSingleton<LibraryDatabase>();
        services.AddTransient<GameLibrary>();
        services.AddSingleton<LibraryWatcher>();

        // Windows-only parts. For another system: implement these and register them here.
        services.AddSingleton<IDriveNotifier, WindowsDriveNotifier>();
        services.AddSingleton<IAppInstaller, WindowsAppInstaller>();
        services.AddSingleton<AvaloniaPickers>();
        services.AddSingleton<IFilePicker>(p => p.GetRequiredService<AvaloniaPickers>());
        services.AddSingleton<IFolderPicker>(p => p.GetRequiredService<AvaloniaPickers>());
        services.AddSingleton<IFolderOpener>(p => p.GetRequiredService<AvaloniaPickers>());

        services.AddSingleton<CloudSyncViewModel>();
        services.AddSingleton<BigPictureViewModel>();
        services.AddSingleton<GameHostViewModel>();
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<Navigator>();
        services.AddTransient<MainViewModel>();
        services.AddSingleton<WelcomeViewModel>();
        // The library is one for the whole app, so it doesn't reconnect to events when the language changes
        services.AddSingleton<LibraryViewModel>();
        // One for the whole app, so a running download isn't lost when the page is built again
        services.AddSingleton<EmulatorViewModel>();
        services.AddTransient<SetupViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<GameDetailViewModel>();

        return services.BuildServiceProvider();
    }
}
