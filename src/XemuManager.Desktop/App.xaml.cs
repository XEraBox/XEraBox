using Microsoft.Extensions.DependencyInjection;

namespace XemuManager.Desktop;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		Theme.Apply(this, Theme.Saved);
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}