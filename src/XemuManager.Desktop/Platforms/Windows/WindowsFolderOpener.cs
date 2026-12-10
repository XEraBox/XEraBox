using XemuManager.Core.Platform;

namespace XemuManager.Desktop.WinUI;

public class WindowsFolderOpener : IFolderOpener
{
    public async Task OpenAsync(string folder) =>
        await Windows.System.Launcher.LaunchFolderPathAsync(folder);
}
