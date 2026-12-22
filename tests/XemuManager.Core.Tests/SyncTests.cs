using XemuManager.Core.Data;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Sync;

namespace XemuManager.Core.Tests;

public sealed class SyncTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("xemu-sync-").FullName;

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    // One "computer": its own data folder and database
    private sealed class Device
    {
        public required string Folder { get; init; }
        public required LibraryDatabase Database { get; init; }
        public required ProfileData Data { get; init; }
        public required ProfileSync Sync { get; init; }
    }

    private Device NewDevice(string name, ICloudStore cloud)
    {
        var folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        var database = new LibraryDatabase(Path.Combine(folder, "xemumanager.db"));
        var data = new ProfileData(folder, database);
        return new Device { Folder = folder, Database = database, Data = data, Sync = new ProfileSync(data, cloud, name) };
    }

    private static void Favorite(Device d, string key, bool value)
    {
        new GameProfileStore(d.Database).Save(new GameProfile { Key = key, IsFavorite = value, PlayedSeconds = 60 });
    }

    private static bool IsFavorite(Device d, string key) => new GameProfileStore(d.Database).Load(key).IsFavorite;

    [Fact]
    public async Task A_new_device_uploads_and_another_one_downloads()
    {
        var cloud = new FolderCloudStore(Path.Combine(_root, "cloud"));
        var a = NewDevice("a", cloud);
        var b = NewDevice("b", cloud);

        Favorite(a, "54540002-0", true);
        File.WriteAllText(Path.Combine(a.Folder, "preferences.json"), "{\"Language\":\"fa\"}");
        Assert.Equal(SyncOutcome.Uploaded, (await a.Sync.SyncAsync()).Outcome);

        Assert.Equal(SyncOutcome.Downloaded, (await b.Sync.SyncAsync()).Outcome);
        Assert.True(IsFavorite(b, "54540002-0"));
        Assert.Contains("fa", File.ReadAllText(Path.Combine(b.Folder, "preferences.json")));
    }

    [Fact]
    public async Task Change_on_one_side_travels_and_nothing_to_do_is_up_to_date()
    {
        var cloud = new FolderCloudStore(Path.Combine(_root, "cloud"));
        var a = NewDevice("a", cloud);
        var b = NewDevice("b", cloud);
        Favorite(a, "1-0", true);
        await a.Sync.SyncAsync();
        await b.Sync.SyncAsync();

        Assert.Equal(SyncOutcome.UpToDate, (await b.Sync.SyncAsync()).Outcome);

        Favorite(b, "2-0", true);
        Assert.Equal(SyncOutcome.Uploaded, (await b.Sync.SyncAsync()).Outcome);
        Assert.Equal(SyncOutcome.Downloaded, (await a.Sync.SyncAsync()).Outcome);
        Assert.True(IsFavorite(a, "2-0"));
        Assert.True(IsFavorite(a, "1-0"));
    }

    [Fact]
    public async Task Changes_on_both_sides_are_a_conflict_and_the_loser_is_backed_up()
    {
        var cloud = new FolderCloudStore(Path.Combine(_root, "cloud"));
        var a = NewDevice("a", cloud);
        var b = NewDevice("b", cloud);
        Favorite(a, "1-0", true);
        await a.Sync.SyncAsync();
        await b.Sync.SyncAsync();

        Favorite(a, "2-0", true);
        Favorite(b, "3-0", true);
        await a.Sync.SyncAsync();
        var result = await b.Sync.SyncAsync();
        Assert.Equal(SyncOutcome.Conflict, result.Outcome);

        // b keeps its own side: a's version is backed up, the cloud now has b's
        await b.Sync.ResolveAsync(keepThisDevice: true);
        Assert.Single(Directory.GetFiles(b.Sync.BackupFolder, "*-cloud.zip"));
        Assert.Equal(SyncOutcome.Downloaded, (await a.Sync.SyncAsync()).Outcome);
        Assert.True(IsFavorite(a, "3-0"));
    }

    [Fact]
    public async Task A_damaged_archive_leaves_the_device_unchanged()
    {
        var folder = Path.Combine(_root, "cloud");
        var cloud = new FolderCloudStore(folder);
        var a = NewDevice("a", cloud);
        var b = NewDevice("b", cloud);
        Favorite(a, "1-0", true);
        await a.Sync.SyncAsync();

        var zip = Directory.GetFiles(folder, "*.zip").Single();
        File.WriteAllBytes(zip, [1, 2, 3]);
        await Assert.ThrowsAnyAsync<Exception>(() => b.Sync.SyncAsync());
        Assert.False(IsFavorite(b, "1-0"));
    }
}
