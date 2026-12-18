using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using XemuManager.Core;
using XemuManager.Core.DownloadManager.Downloader;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.DownloadManager.ReleaseManager;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;
using XemuManager.Desktop.ViewModels;
using XemuManager.Desktop.Views;

namespace XemuManager.Desktop;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		AddConfiguration(builder.Configuration);
		AddServices(builder.Services, builder.Configuration);

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

	/// <summary>
	/// appsettings.json embedded in the app: release info and defaults
	/// </summary>
	private static void AddConfiguration(ConfigurationManager configuration)
	{
		var appSettings = Assembly.GetExecutingAssembly()
			.GetManifestResourceStream("XemuManager.Desktop.appsettings.json");
		if (appSettings is not null)
			configuration.AddJsonStream(appSettings);

	}

	private static void AddServices(IServiceCollection services, IConfiguration configuration)
	{
		services.Configure<XemuOptions>(configuration.GetSection(XemuOptions.SectionName));
		// این دیرتر اجرا می‌شه (اولین باری که کسی تنظیمات xemu رو بخواد)، وقتی محل داده‌ها معلومه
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
		services.AddSingleton<IControllerList, SdlControllerList>();
		services.AddSingleton<WelcomeViewModel>();
		services.AddTransient<WelcomePage>();

		services.AddHttpClient<IGitHubReleaseManager, GitHubReleaseManager>();
		services.AddHttpClient<IFileDownloader, FileDownloader>();
		services.AddHttpClient<CoverStore>();
		services.AddTransient<IDownloader, Downloader>();
		services.AddTransient<XemuInstaller>();
		services.AddTransient<XemuLauncher>();
		services.AddTransient<XemuConfig>();
		// یکی برای کل برنامه، چون باید بدونه الان بازی‌ای در حال اجراست یا نه
		services.AddSingleton<GameRunner>();
		services.AddTransient<GameProfileStore>();
		services.AddTransient<GamePlayer>();
		services.AddTransient<UpdateCheck>();
		services.AddTransient<AppUpdater>();
		services.AddSingleton<AppUpdateViewModel>();
		services.AddTransient<GameDetailViewModel>();
		services.AddTransient<GameDetailPage>();

		// یک دیتابیس برای کل برنامه
		services.AddSingleton<LibraryDatabase>();
		services.AddTransient<GameLibrary>();
		services.AddSingleton<LibraryWatcher>();
		AddPlatformServices(services);

		// هر صفحه و ViewModel خودش
		// کتابخانه یکی برای کل برنامه، تا با عوض شدن زبان دوباره به رویدادها وصل نشه
		services.AddSingleton<LibraryViewModel>();
		services.AddTransient<LibraryPage>();
		// یکی برای کل برنامه، تا دانلودِ در حال انجام با ساخته شدن دوباره صفحه گم نشه و دو بار شروع نشه
		services.AddSingleton<EmulatorViewModel>();
		services.AddTransient<EmulatorPage>();
		services.AddTransient<SetupViewModel>();
		services.AddTransient<SetupPage>();
		services.AddTransient<SettingsViewModel>();
		services.AddTransient<SettingsPage>();
	}

	/// <summary>
	/// تنها جایی که به سیستم‌عامل بستگی داره.
	/// برای مک: همین سه تا interface رو توی Platforms/MacCatalyst پیاده کن و اینجا اضافه کن.
	/// </summary>
	private static void AddPlatformServices(IServiceCollection services)
	{
#if WINDOWS
		services.AddSingleton<IDriveNotifier, WinUI.WindowsDriveNotifier>();
		services.AddSingleton<IFolderPicker, WinUI.WindowsFolderPicker>();
		services.AddSingleton<IFolderOpener, WinUI.WindowsFolderOpener>();
		services.AddSingleton<IAppInstaller, WinUI.WindowsAppInstaller>();
#endif
	}
}
