namespace XemuManager.Core.DownloadManager.ReleaseManager;

public interface IGitHubReleaseManager
{
    Task<GitHubRelease?> GetLatestReleaseAsync(
        string owner,
        string repo,
        Func<GitHubAsset, bool>? filter = null,
        CancellationToken cancellationToken = default);

    /// <returns>The newest releases, pre-releases included.</returns>
    Task<IReadOnlyList<GitHubRelease>> GetReleasesAsync(
        string owner,
        string repo,
        CancellationToken cancellationToken = default);
}
