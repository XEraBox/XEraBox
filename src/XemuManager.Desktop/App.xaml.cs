using Microsoft.Extensions.DependencyInjection;

namespace XemuManager.Desktop;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		AppLanguage.LoadSaved();
		Theme.Apply(this, Theme.Saved);
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell())
		{
			// از این کوچک‌تر بشه، منو و کارت‌ها به هم می‌ریزن
			MinimumWidth = 1100,
			MinimumHeight = 650,
		};
	}
}