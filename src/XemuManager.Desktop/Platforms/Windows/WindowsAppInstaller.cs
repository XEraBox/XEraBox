using System.Diagnostics;
using Microsoft.Win32;
using XemuManager.Core;
using XemuManager.Core.Platform;

namespace XemuManager.Desktop.WinUI;

public class WindowsAppInstaller : IAppInstaller
{
    // The AppId in installer/XemuManager.iss
    private const string UninstallKey =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{7B1D4E9A-3C52-4F6B-9A1E-2D8C5F4B6A10}_is1";

    public void Start(string installerPath)
    {
        var start = new ProcessStartInfo(installerPath) { UseShellExecute = false };
        foreach (var argument in new[]
                 {
                     "/SILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/CLOSEAPPLICATIONS",
                     "/relaunch=1", "/DIR=" + AppPaths.Home,
                 })
            start.ArgumentList.Add(argument);

        // A copy from the zip or on a USB drive: update the files, leave this computer alone
        if (!IsInstalledHere())
            start.ArgumentList.Add("/portable=1");

        Process.Start(start);
    }

    private static bool IsInstalledHere()
    {
        using var key = Registry.CurrentUser.OpenSubKey(UninstallKey);
        return key?.GetValue("InstallLocation") is string location &&
               Path.TrimEndingDirectorySeparator(location)
                   .Equals(AppPaths.Home, StringComparison.OrdinalIgnoreCase);
    }
}
