using XemuManager.Desktop.ViewModels;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace XemuManager.Desktop.Views.Controls;

public partial class Sidebar : ContentView
{
    public Sidebar()
    {
        InitializeComponent();
        Active = "Library";
        // برچسب آپدیت از همون ViewModel مشترک خبر می‌گیره
        UpdateBadge.BindingContext = IPlatformApplication.Current!.Services.GetRequiredService<AppUpdateViewModel>();
    }

    // کدوم آیتم روشن باشه. هر صفحه توی XAML خودش مشخص می‌کنه.
    public string Active
    {
        set
        {
            Highlight(LibraryItem, LibraryText, LibraryIcon, value == "Library");
            Highlight(EmulatorItem, EmulatorText, EmulatorIcon, value == "Emulator");
            Highlight(SetupItem, SetupText, SetupIcon, value == "Setup");
            Highlight(SettingsItem, SettingsText, SettingsIcon, value == "Settings");
        }
    }

    // SetDynamicResource: رنگ با عوض شدن تم خودش عوض می‌شه
    private static void Highlight(Border item, Label text, Path icon, bool on)
    {
        item.SetDynamicResource(BackgroundColorProperty, on ? "XSelected" : "XSidebar");
        text.SetDynamicResource(Label.TextColorProperty, on ? "XText" : "XTextSoft");
        icon.SetDynamicResource(Path.StrokeProperty, on ? "XAccentText" : "XTextSoft");
    }

    // دو تا اسلش یعنی: برو به این صفحه اصلی
    private async void OnLibraryTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//LibraryPage");

    private async void OnEmulatorTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//EmulatorPage");

    private async void OnSetupTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//SetupPage");

    private async void OnSettingsTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//SettingsPage");
}
