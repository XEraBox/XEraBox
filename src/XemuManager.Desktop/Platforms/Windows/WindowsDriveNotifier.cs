using Windows.Devices.Enumeration;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;

namespace XemuManager.Desktop.WinUI;

/// <summary>
/// ویندوز وقتی هاردی وصل یا جدا بشه خبر می‌ده؛ ما هم به LibraryWatcher می‌گیم دوباره نگاه کنه.
/// </summary>
public class WindowsDriveNotifier(LibraryWatcher library) : IDriveNotifier
{
    // همه درایوها (فلش، هارد اکسترنال و ...) که الان فعالن
    private const string Volumes =
        "System.Devices.InterfaceClassGuid:=\"{53F5630D-B6BF-11D0-94F2-00A0C91EFB8B}\"" +
        " AND System.Devices.InterfaceEnabled:=System.StructuredQueryType.Boolean#True";

    private DeviceWatcher? _devices;
    private bool _ready;

    public void Start()
    {
        if (_devices is not null)
            return;

        _devices = DeviceInformation.CreateWatcher(Volumes, null, DeviceInformationKind.DeviceInterface);

        // اولِ کار، درایوهای موجود رو هم Added حساب می‌کنه؛ اونا خبر جدید نیستن
        _devices.Added += (_, _) => { if (_ready) _ = CheckAsync(); };
        _devices.Removed += (_, _) => _ = CheckAsync();
        // بدون این، ویندوز بقیه خبرها رو هم درست نمی‌فرسته
        _devices.Updated += (_, _) => { };
        _devices.EnumerationCompleted += (_, _) => _ready = true;

        _devices.Start();
    }

    // درایو تازه‌وصل‌شده ممکنه چند ثانیه طول بکشه تا قابل خوندن بشه
    private async Task CheckAsync()
    {
        foreach (var seconds in new[] { 0, 2, 5 })
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds));
            library.CheckDrives();
        }
    }
}
