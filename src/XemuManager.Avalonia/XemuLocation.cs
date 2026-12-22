using Microsoft.Extensions.Options;
using XemuManager.Core;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Services;

namespace XemuManager.Ui;

/// <summary>پوشه‌ای که امولاتور توش نصبه؛ کاربر می‌تونه عوضش کنه</summary>
public class XemuLocation(IOptions<XemuOptions> options)
{
    private const string Key = "xemuFolder";

    public string Current => options.Value.InstallDirectory;

    // پوشه‌ای که بیرون برنامه باشه، با فلش جابه‌جا نمی‌شه
    public bool LeftBehindOnUsb =>
        XemuFolder.SameFolder(AppPaths.Data, Path.Combine(AppPaths.Home, "Data")) &&
        !Path.GetFullPath(Current).StartsWith(AppPaths.Home + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    // موقع ساخته شدن تنظیمات صدا زده می‌شه
    public static void ApplySaved(XemuOptions options)
    {
        options.ConfigsDirectory = Path.Combine(AppPaths.Data, "configs");
        if (AppSettings.Get(Key, "") is { Length: > 0 } saved)
            options.InstallDirectory = PortablePath.Resolve(saved);
    }

    /// <returns>True اگه فایل‌های xemu به پوشه جدید کپی شدن</returns>
    public async Task<bool> ChangeAsync(string picked)
    {
        var target = XemuFolder.Target(picked);
        var copied = await Task.Run(() => XemuFolder.Copy(Current, target));

        // همه جای برنامه همین یک آبجکت رو می‌خونن، پس از همین لحظه عوض می‌شه
        options.Value.InstallDirectory = target;
        AppSettings.Set(Key, PortablePath.Store(target));
        return copied;
    }
}
