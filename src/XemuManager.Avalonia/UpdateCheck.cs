using XemuManager.Core.Localization;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Services;
using XemuManager.Ui.ViewModels;

namespace XemuManager.Ui;

/// <summary>موقع باز شدن برنامه نگاه می‌کنه خودش یا xemu نسخه جدید داده یا نه</summary>
public class UpdateCheck(XemuInstaller installer, AppUpdateViewModel app, Navigator navigator)
{
    private static bool _done;

    public static bool Enabled
    {
        get => !bool.TryParse(AppSettings.Get("checkUpdates", "true"), out var on) || on;
        set => AppSettings.Set("checkUpdates", value);
    }

    public async Task RunOnceAsync()
    {
        if (_done || !Enabled)
            return;
        _done = true;

        // اول خود برنامه
        await app.CheckQuietlyAsync();

        try
        {
            if (installer.InstalledVersion() is not { } installed || installed == "unknown version")
                return;

            var latest = await installer.LatestVersionAsync();
            if (latest == installed)
                return;

            if (await Dialogs.AskAsync(Loc.T("Update.Title", latest),
                    Loc.T("Update.Message", installed), Loc.T("Update.Open"), Loc.T("Update.Later")))
                navigator.Go("Emulator");
        }
        catch (Exception ex)
        {
            // بدون اینترنت مزاحم کاربر نمی‌شیم
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
