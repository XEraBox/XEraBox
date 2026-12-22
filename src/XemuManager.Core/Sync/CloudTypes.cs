namespace XemuManager.Core.Sync;

/// <summary>What the cloud holds: one archive with the user's profile.</summary>
/// <param name="Hash">Fingerprint of the files inside, not of the archive.</param>
/// <param name="Version">Changes with every upload; used to notice that another device got there first.</param>
public sealed record CloudSave(string Hash, string Device, DateTimeOffset Modified, string Version);

/// <summary>A place that keeps one archive. Google Drive and Dropbox implement this.</summary>
public interface ICloudStore
{
    Task<CloudSave?> FindAsync(CancellationToken cancel = default);

    Task<byte[]> DownloadAsync(CloudSave save, CancellationToken cancel = default);

    /// <param name="replaces">The version this upload is based on; null when the cloud had nothing.</param>
    /// <returns>False, leaving the cloud alone, when it has changed since then.</returns>
    Task<bool> UploadAsync(byte[] archive, string hash, string device, DateTimeOffset modified,
        string? replaces, CancellationToken cancel = default);
}

/// <summary>The user's cloud account. Signing in needs a browser, so the app supplies it.</summary>
public interface ICloudAccount
{
    string Name { get; }

    /// <summary>False when this build was not given the keys it needs to offer sign-in.</summary>
    bool IsAvailable { get; }

    bool IsSignedIn { get; }

    Task SignInAsync(CancellationToken cancel = default);

    void SignOut();

    ICloudStore Store { get; }
}

public enum SyncOutcome { Nothing, UpToDate, Uploaded, Downloaded, Conflict }

/// <param name="Cloud">The other side of a conflict.</param>
/// <param name="LocalModified">When this device's side was last written.</param>
public sealed record SyncResult(SyncOutcome Outcome, CloudSave? Cloud = null, DateTimeOffset? LocalModified = null);
