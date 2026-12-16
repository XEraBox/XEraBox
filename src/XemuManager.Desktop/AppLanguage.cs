using System.Globalization;
using XemuManager.Core.Localization;

namespace XemuManager.Desktop;

/// <summary>زبانی که کاربر انتخاب کرده</summary>
public static class AppLanguage
{
    private const string PreferenceKey = "language";

    // بار اول: زبان خود ویندوز، اگه ترجمه‌اش رو داریم؛ وگرنه انگلیسی
    public static void LoadSaved() => Loc.Use(AppSettings.Get(
        PreferenceKey, CultureInfo.CurrentUICulture.Name));

    public static void Save(string code) => AppSettings.Set(PreferenceKey, code);

    public static FlowDirection Direction =>
        Loc.Current.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    // متن‌ها موقع ساخته شدن صفحه خونده می‌شن، پس صفحه‌ها رو از نو می‌سازیم
    public static async Task ChangeAsync(string code)
    {
        AppSettings.Set(PreferenceKey, code);
        Loc.Use(code);

        Application.Current!.Windows[0].Page = new AppShell();
        await Shell.Current.GoToAsync("//SettingsPage");
    }
}
