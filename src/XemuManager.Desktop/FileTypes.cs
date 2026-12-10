namespace XemuManager.Desktop;

/// <summary>فیلتر پنجره انتخاب فایل؛ هر سیستم‌عامل شکل خودش رو داره</summary>
public static class FileTypes
{
    public static FilePickerFileType Of(params string[] extensions) =>
        new(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.WinUI] = extensions,
            // مک پسوند قبول نمی‌کنه؛ "public.data" یعنی هر فایلی، و بعدش خودمون چک می‌کنیم
            [DevicePlatform.MacCatalyst] = ["public.data"],
        });
}
