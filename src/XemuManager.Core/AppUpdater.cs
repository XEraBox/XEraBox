using System.Security.Cryptography;
using XemuManager.Core.DownloadManager.Exceptions;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.DownloadManager.ReleaseManager;

namespace XemuManager.Core;

/// <summary>A newer version of XEraBox and its installer.</summary>
public record AppRelease(Version Version, GitHubAsset Installer);

/// <summary>Finds and downloads new versions of XEraBox from its GitHub releases.</summary>
public class AppUpdater(IGitHubReleaseManager releases, IFileDownloader downloader)
{
    private const string Owner = "XEraBox";
    private const string Repo = "XEraBox";

    /// <summary>The release file for this system: the installer on Windows, an archive elsewhere.</summary>
    public static string InstallerSuffix { get; } = OperatingSystem.IsWindows()
        ? "-setup.exe"
        : OperatingSystem.IsMacOS()
            ? $"-macos-{ArchitectureName}.zip"
            : $"-linux-{ArchitectureName}.tar.gz";

    private static string ArchitectureName =>
        System.Runtime.InteropServices.RuntimeInformation.OSArchitecture ==
        System.Runtime.InteropServices.Architecture.Arm64 ? "arm64" : "x64";

    /// <returns>The newest release above <paramref name="current"/>, or null.</returns>
    public async Task<AppRelease?> CheckAsync(string current, CancellationToken cancellationToken = default) =>
        Newest(await releases.GetReleasesAsync(Owner, Repo, cancellationToken), current);

    // Our releases are marked "pre-release" while in beta, so those count too
    public static AppRelease? Newest(IEnumerable<GitHubRelease> list, string current)
    {
        var installed = ParseVersion(current);
        return list
            .Where(release => !release.Draft)
            .Select(release => (Version: ParseVersion(release.TagName),
                Installer: release.Assets.FirstOrDefault(a =>
                    a.Name.EndsWith(InstallerSuffix, StringComparison.OrdinalIgnoreCase))))
            .Where(x => x.Installer is not null && x.Version > installed)
            .OrderByDescending(x => x.Version)
            .Select(x => new AppRelease(x.Version, x.Installer!))
            .FirstOrDefault();
    }

    /// <summary>"v0.2.0-beta" is 0.2.0. Something unreadable is 0.0.0.</summary>
    public static Version ParseVersion(string text) =>
        Version.TryParse(text.TrimStart('v', 'V').Split('-', '+')[0], out var version)
            ? new Version(version.Major, version.Minor, Math.Max(version.Build, 0))
            : new Version(0, 0, 0);

    /// <returns>The downloaded installer, checked against the hash GitHub lists.</returns>
    public async Task<string> DownloadAsync(
        AppRelease release,
        CancellationToken cancellationToken = default,
        IProgress<DownloadProgress>? progress = null)
    {
        var folder = Directory.CreateTempSubdirectory("xemu-manager-update-").FullName;
        var path = Path.Combine(folder, Path.GetFileName(release.Installer.Name));
        await downloader.DownloadFileAsync(release.Installer.BrowserDownloadUrl, path, cancellationToken, progress);

        if (release.Installer.Digest is { } digest && digest.StartsWith("sha256:", StringComparison.Ordinal))
        {
            await using var file = File.OpenRead(path);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, cancellationToken));
            if (!hash.Equals(digest["sha256:".Length..], StringComparison.OrdinalIgnoreCase))
            {
                file.Close();
                File.Delete(path);
                throw new DownloadException(DownloadError.IncompleteFile);
            }
        }

        return path;
    }
}
