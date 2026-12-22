using System.Text.RegularExpressions;
using XemuManager.Core.DownloadManager.Downloader;
using XemuManager.Core.DownloadManager.Exceptions;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.DownloadManager.ReleaseManager;

namespace XemuManager.Core.Xemu;

/// <summary>Downloads Xenia Canary (the Xbox 360 emulator) from its official GitHub releases into Data\xenia.</summary>
public class XeniaInstaller(IDownloader downloader, IGitHubReleaseManager releases, XeniaLauncher launcher)
{
    private const string Owner = "xenia-canary";
    private const string Repo = "xenia-canary-releases";

    // The Windows build is the zip with "windows" in its name
    private static readonly Regex Asset = new(@"windows.*\.zip$", RegexOptions.IgnoreCase);

    public static string InstallDirectory => Path.Combine(AppPaths.Data, "xenia");

    private static string VersionFile => Path.Combine(InstallDirectory, "version.txt");

    /// <returns>The version we installed, or null if Xenia was not installed by us.</returns>
    public string? InstalledVersion() =>
        File.Exists(Path.Combine(InstallDirectory, "xenia_canary.exe"))
            ? File.Exists(VersionFile) ? File.ReadAllText(VersionFile).Trim() : "unknown version"
            : null;

    public async Task<string> LatestVersionAsync(CancellationToken cancellationToken = default)
    {
        var release = await releases.GetLatestReleaseAsync(Owner, Repo, null, cancellationToken)
                      ?? throw new DownloadException(DownloadError.NotFound);
        return release.TagName;
    }

    /// <returns>The folder Xenia was installed into. It is also remembered as the Xenia to use.</returns>
    public async Task<string> InstallAsync(CancellationToken cancellationToken = default,
        IProgress<DownloadProgress>? progress = null)
    {
        var version = await LatestVersionAsync(cancellationToken);
        var folder = await downloader.DownloadAsync(Owner, Repo, asset => Asset.IsMatch(asset.Name),
            InstallDirectory, cancellationToken, progress);

        await File.WriteAllTextAsync(VersionFile, version, cancellationToken);
        launcher.SetPath(folder);
        return folder;
    }
}
