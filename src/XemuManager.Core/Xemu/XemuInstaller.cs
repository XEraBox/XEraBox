using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using XemuManager.Core.DownloadManager.Downloader;
using XemuManager.Core.DownloadManager.Exceptions;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.DownloadManager.ReleaseManager;

namespace XemuManager.Core.Xemu;

public class XemuInstaller(IDownloader downloader, IGitHubReleaseManager releases, IOptions<XemuOptions> options)
{
    private readonly IDownloader _downloader = downloader;
    private readonly XemuOptions _options = options.Value;

    public string InstallDirectory => _options.InstallDirectory;

    private string VersionFile => Path.Combine(InstallDirectory, "version.txt");

    /// <returns>The installed version, or null if xemu is not installed.</returns>
    public string? InstalledVersion()
    {
        if (!File.Exists(Path.Combine(InstallDirectory, XemuPlatform.Current.Executable)))
            return null;
        return File.Exists(VersionFile) ? File.ReadAllText(VersionFile).Trim() : "unknown version";
    }

    /// <returns>The version number of the newest release on GitHub.</returns>
    public async Task<string> LatestVersionAsync(CancellationToken cancellationToken = default)
    {
        var release = await releases.GetLatestReleaseAsync(
                          _options.Release.Owner, _options.Release.Repo, null, cancellationToken)
                      ?? throw new DownloadException(DownloadError.NotFound);
        return release.TagName.TrimStart('v');
    }

    /// <returns>The folder xemu was installed into.</returns>
    public async Task<string> InstallAsync(
        CancellationToken cancellationToken = default,
        IProgress<DownloadProgress>? progress = null)
    {
        var platform = XemuPlatform.Current;
        var assetRegex = new Regex(platform.AssetPattern, RegexOptions.IgnoreCase);
        var version = await LatestVersionAsync(cancellationToken);

        var installDirectory = await _downloader.DownloadAsync(
            _options.Release.Owner,
            _options.Release.Repo,
            asset => assetRegex.IsMatch(asset.Name),
            _options.InstallDirectory,
            cancellationToken,
            progress);

        RenameToExecutable(installDirectory, platform, assetRegex);
        await File.WriteAllTextAsync(VersionFile, version, cancellationToken);
        return installDirectory;
    }

    /// <summary>
    /// A single-file asset (e.g. an AppImage) keeps its versioned name after download.
    /// Rename it to the fixed name the launcher looks for. Zip assets are already extracted
    /// and deleted, so nothing matches and nothing happens.
    /// </summary>
    private static void RenameToExecutable(string installDirectory, XemuPlatform platform, Regex assetRegex)
    {
        var downloaded = Directory.EnumerateFiles(installDirectory)
            .FirstOrDefault(path => assetRegex.IsMatch(Path.GetFileName(path)));
        if (downloaded is null)
            return;

        File.Move(downloaded, Path.Combine(installDirectory, platform.Executable), overwrite: true);
    }
}
