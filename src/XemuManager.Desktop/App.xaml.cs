using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using XemuManager.Core;
using XemuManager.Core.Platform;
using XemuManager.Core.Localization;
using XemuManager.Desktop.Views;

namespace XemuManager.Desktop;

public partial class App : Application
{
	// با --setup می‌شه صفحه راه‌اندازی رو دوباره دید
	private static readonly bool ShowSetup =
		AppPaths.NeedsSetup || Environment.GetCommandLineArgs().Contains("--setup");

	public App()
	{
		InitializeComponent();

		// بار اول هنوز نمی‌دونیم داده‌ها کجان، پس چیزی نمی‌خونیم و نمی‌نویسیم
		if (ShowSetup)
		{
			Loc.Use(CultureInfo.CurrentUICulture.Name);
			Theme.Apply(this, 0, save: false);
		}
		else
		{
			AppLanguage.LoadSaved();
			Theme.Apply(this, Theme.Saved);
		}
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		Page first = ShowSetup
			? IPlatformApplication.Current!.Services.GetRequiredService<WelcomePage>()
			: new AppShell();

		// دسته‌ها رو از همین حالا پیدا می‌کنیم تا موقع باز شدن تنظیمات بازی آماده باشن
		Task.Run(() => IPlatformApplication.Current!.Services.GetRequiredService<IControllerList>().Connected());

		return new Window(first)
		{
			Title = "Xemu Manager",
			// از این کوچک‌تر بشه، منو و کارت‌ها به هم می‌ریزن
			MinimumWidth = 1100,
			MinimumHeight = 650,
		};
	}
}