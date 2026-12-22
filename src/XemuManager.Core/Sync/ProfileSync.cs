namespace XemuManager.Core.Sync;

/// <summary>
/// Keeps the profile equal on this device and in the cloud. It remembers what both sides looked like after
/// the last sync, which tells which of them changed since. When both did, the user decides.
/// Nothing is overwritten without a backup.
/// </summary>
public sealed class ProfileSync(ProfileData data, ICloudStore cloud, string device)
{
    private const int BackupsKept = 10;

    private string MemoryPath => Path.Combine(data.Folder, "sync", "last.hash");
    public string BackupFolder => Path.Combine(data.Folder, "sync", "backups");

    public async Task<SyncResult> SyncAsync(CancellationToken cancel = default)
    {
        var local = data.Read();
        var remote = await cloud.FindAsync(cancel);

        if (remote is null)
            return local.IsEmpty ? new(SyncOutcome.Nothing) : await UploadAsync(local, null, cancel);
        if (local.IsEmpty)
            return await DownloadAsync(local, remote, cancel);

        if (local.Hash == remote.Hash)
        {
            Remember(remote.Hash);
            return new(SyncOutcome.UpToDate);
        }

        var last = File.Exists(MemoryPath) ? File.ReadAllText(MemoryPath) : null;
        if (last == remote.Hash)
            return await UploadAsync(local, remote, cancel);    // only this device changed
        if (last == local.Hash)
            return await DownloadAsync(local, remote, cancel);  // only the cloud changed
        return new(SyncOutcome.Conflict, remote, local.Modified);
    }

    /// <summary>Ends a conflict. The side that loses is kept in the backup folder.</summary>
    public async Task<SyncResult> ResolveAsync(bool keepThisDevice, CancellationToken cancel = default)
    {
        var local = data.Read();
        var remote = await cloud.FindAsync(cancel);
        if (remote is null || local.IsEmpty)
            return await SyncAsync(cancel);

        if (!keepThisDevice)
            return await DownloadAsync(local, remote, cancel);

        Backup("cloud", await cloud.DownloadAsync(remote, cancel));
        return await UploadAsync(local, remote, cancel);
    }

    private async Task<SyncResult> UploadAsync(ProfileBundle local, CloudSave? replaces, CancellationToken cancel)
    {
        var hash = local.Hash;
        if (await cloud.UploadAsync(local.Pack(), hash, device, local.Modified, replaces?.Version, cancel))
        {
            Remember(hash);
            return new(SyncOutcome.Uploaded);
        }
        // Another device uploaded in the meantime
        return new(SyncOutcome.Conflict, await cloud.FindAsync(cancel), local.Modified);
    }

    private async Task<SyncResult> DownloadAsync(ProfileBundle local, CloudSave remote, CancellationToken cancel)
    {
        var incoming = ProfileBundle.Unpack(await cloud.DownloadAsync(remote, cancel));
        if (incoming.Hash != remote.Hash)
            throw new InvalidDataException("The profile in the cloud is damaged; this device was left unchanged.");

        if (!local.IsEmpty)
            Backup("device", local.Pack());
        data.Apply(incoming);
        // Profiles of games that only this device knows stay, so the sides may differ now; the next sync uploads the union
        Remember(remote.Hash);
        return new(SyncOutcome.Downloaded, remote);
    }

    /// <summary>Call after signing out: what was remembered belongs to that account.</summary>
    public void Forget()
    {
        if (File.Exists(MemoryPath))
            File.Delete(MemoryPath);
    }

    private void Remember(string hash)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(MemoryPath)!);
        File.WriteAllText(MemoryPath, hash);
    }

    private void Backup(string side, byte[] archive)
    {
        Directory.CreateDirectory(BackupFolder);
        File.WriteAllBytes(Path.Combine(BackupFolder, $"{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{side}.zip"), archive);
        foreach (var old in Directory.GetFiles(BackupFolder, "*.zip").OrderDescending().Skip(BackupsKept))
            File.Delete(old);
    }
}
