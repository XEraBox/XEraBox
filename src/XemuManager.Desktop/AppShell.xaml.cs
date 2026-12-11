using XemuManager.Desktop.Views;

namespace XemuManager.Desktop;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		FlowDirection = AppLanguage.Direction;

		// صفحه‌ای که روی یک صفحه دیگه باز می‌شه و دکمه برگشت داره
		Routing.RegisterRoute(nameof(GameDetailPage), typeof(GameDetailPage));
	}
}
