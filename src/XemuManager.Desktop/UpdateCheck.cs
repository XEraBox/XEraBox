using XemuManager.Core.Localization;
using XemuManager.Core.Xemu;

namespace XemuManager.Desktop;

/// <summary>موقع باز شدن برنامه نگاه می‌کنه xemu نسخه جدید داده یا نه</summary>
public class UpdateCheck(XemuInstaller installer)
{
    private static bool _done;

    public static bool Enabled
    {
        get => Preferences.Default.Get("checkUpdates", true);
        set => Preferences.Default.Set("checkUpdates", value);
    }

    public async Task RunOnceAsync()
    {
        if (_done || !Enabled)
            return;
        _done = true;

        try
        {
            if (installer.InstalledVersion() is not { } installed || installed == "unknown version")
                return;

            var latest = await installer.LatestVersionAsync();
            if (latest == installed)
                return;

            if (await Shell.Current.DisplayAlertAsync(Loc.T("Update.Title", latest),
                    Loc.T("Update.Message", installed), Loc.T("Update.Open"), Loc.T("Update.Later")))
                await Shell.Current.GoToAsync("//EmulatorPage");
        }
        catch (Exception ex)
        {
            // بدون اینترنت مزاحم کاربر نمی‌شیم
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
