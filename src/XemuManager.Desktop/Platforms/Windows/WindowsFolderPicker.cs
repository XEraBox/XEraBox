using Windows.Storage.Pickers;
using WinRT.Interop;
using XemuManager.Core.Platform;

namespace XemuManager.Desktop.WinUI;

// MAUI خودش انتخاب پوشه نداره، پس از خود ویندوز می‌گیریم
public class WindowsFolderPicker : IFolderPicker
{
    public async Task<string?> PickAsync()
    {
        var picker = new FolderPicker();
        picker.FileTypeFilter.Add("*");

        // ویندوز باید بدونه پنجره انتخاب پوشه روی کدوم پنجره باز بشه
        var window = (Microsoft.UI.Xaml.Window)Application.Current!.Windows[0].Handler!.PlatformView!;
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(window));

        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }
}
