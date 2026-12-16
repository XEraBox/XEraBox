using XemuManager.Core;

namespace XemuManager.Desktop;

/// <summary>انتخاب‌های کاربر (زبان، تم، ...) که کنار بقیه داده‌ها ذخیره می‌شن</summary>
public static class AppSettings
{
    private static readonly UserPreferences Saved = new(Path.Combine(AppPaths.Data, "preferences.json"));

    public static string Get(string key, string fallback)
    {
        // نسخه 0.1.0 این‌ها رو توی Preferences ویندوز نگه می‌داشت
        if (!Saved.Has(key) && Preferences.Default.ContainsKey(key))
            Saved.Set(key, key switch
            {
                "theme" => Preferences.Default.Get(key, 0).ToString(),
                "checkUpdates" => Preferences.Default.Get(key, true).ToString(),
                _ => Preferences.Default.Get(key, fallback),
            });

        return Saved.Get(key) ?? fallback;
    }

    public static void Set(string key, object value) => Saved.Set(key, value.ToString()!);
}
