

namespace XemuManager.Core.DownloadManager.ReleaseManager;

public record GitHubRelease(string TagName, 
    DateTimeOffset PublishedAt,
    IReadOnlyList<GitHubAsset> Assets,
    bool Draft = false);

public record GitHubAsset(string Name, Uri BrowserDownloadUrl, long Size, string? Digest = null);
