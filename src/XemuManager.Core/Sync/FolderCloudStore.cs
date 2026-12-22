using System.Text.Json;

namespace XemuManager.Core.Sync;

/// <summary>
/// Keeps the archive in a folder. Stands in for a real cloud in tests, and also works with a folder that
/// another program keeps in sync (OneDrive, Syncthing, Google Drive for desktop).
/// </summary>
public sealed class FolderCloudStore(string folder) : ICloudStore
{
    private string InfoPath => Path.Combine(folder, "profile.json");
    private string ArchivePath(string version) => Path.Combine(folder, $"profile.{version}.zip");

    public async Task<CloudSave?> FindAsync(CancellationToken cancel = default) =>
        File.Exists(InfoPath)
            ? JsonSerializer.Deserialize<CloudSave>(await File.ReadAllTextAsync(InfoPath, cancel))
            : null;

    public Task<byte[]> DownloadAsync(CloudSave save, CancellationToken cancel = default) =>
        File.ReadAllBytesAsync(ArchivePath(save.Version), cancel);

    public async Task<bool> UploadAsync(byte[] archive, string hash, string device, DateTimeOffset modified,
        string? replaces, CancellationToken cancel = default)
    {
        var current = await FindAsync(cancel);
        if (current?.Version != replaces)
            return false;

        Directory.CreateDirectory(folder);
        var save = new CloudSave(hash, device, modified, Guid.NewGuid().ToString("N"));
        await File.WriteAllBytesAsync(ArchivePath(save.Version), archive, cancel);

        // The description is replaced last, so it never points at a half-written archive
        var temp = InfoPath + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(save), cancel);
        File.Move(temp, InfoPath, true);

        if (current is not null)
            File.Delete(ArchivePath(current.Version));
        return true;
    }
}
