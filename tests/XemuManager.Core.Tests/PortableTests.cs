using XemuManager.Core.DownloadManager.ReleaseManager;

namespace XemuManager.Core.Tests;

public sealed class PortableTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("xemu-portable-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData(@"E:\Xemu Manager\Games\a.iso", @"Games\a.iso")]
    [InlineData(@"E:\Roms\a.iso", @"\Roms\a.iso")]
    [InlineData(@"D:\Roms\a.iso", @"D:\Roms\a.iso")]
    [InlineData(@"\\server\share\a.iso", @"\\server\share\a.iso")]
    public void Paths_on_the_apps_drive_are_saved_without_the_letter(string path, string stored)
    {
        Assert.Equal(stored, PortablePath.Store(path, @"E:\Xemu Manager", @"C:\"));
    }

    [Theory]
    [InlineData(@"Games\a.iso", @"F:\Xemu Manager\Games\a.iso")]
    [InlineData(@"\Roms\a.iso", @"F:\Roms\a.iso")]
    [InlineData(@"D:\Roms\a.iso", @"D:\Roms\a.iso")]
    public void Saved_paths_follow_the_drive_letter(string stored, string path)
    {
        Assert.Equal(path, PortablePath.Resolve(stored, @"F:\Xemu Manager"));
    }

    [Fact]
    public void The_Windows_drive_keeps_full_paths()
    {
        Assert.Equal(@"C:\Roms\a.iso", PortablePath.Store(@"C:\Roms\a.iso", @"C:\Apps\Xemu Manager", @"C:\"));
    }

    [Fact]
    public void Old_data_is_copied_once_and_kept()
    {
        var home = Directory.CreateDirectory(Path.Combine(_root, "app")).FullName;
        var old = Directory.CreateDirectory(Path.Combine(_root, "old")).FullName;
        Directory.CreateDirectory(Path.Combine(old, "covers"));
        File.WriteAllText(Path.Combine(old, "xemumanager.db"), "old");
        File.WriteAllText(Path.Combine(old, "covers", "a.jpg"), "cover");

        var data = DataFolder.Choose(home, old);

        Assert.Equal(Path.Combine(home, "Data"), data);
        Assert.Equal("cover", File.ReadAllText(Path.Combine(data, "covers", "a.jpg")));
        Assert.True(File.Exists(Path.Combine(old, "xemumanager.db")));

        // What the new version saved is never overwritten
        File.WriteAllText(Path.Combine(data, "xemumanager.db"), "new");
        DataFolder.Choose(home, old);
        Assert.Equal("new", File.ReadAllText(Path.Combine(data, "xemumanager.db")));
    }

    [Fact]
    public void Setup_is_asked_only_when_there_is_nothing_yet()
    {
        var home = Directory.CreateDirectory(Path.Combine(_root, "app")).FullName;
        var old = Path.Combine(_root, "old");

        Assert.True(DataFolder.NeedsSetup(home, old));

        DataFolder.SaveChoice(home, old, portable: false);
        Assert.False(DataFolder.NeedsSetup(home, old));
        Assert.Equal(old, DataFolder.Choose(home, old));

        DataFolder.SaveChoice(home, old, portable: true);
        Assert.Equal(Path.Combine(home, "Data"), DataFolder.Choose(home, old));
    }

    [Fact]
    public void Xemu_is_copied_to_its_own_folder_and_the_old_one_stays()
    {
        var from = Directory.CreateDirectory(Path.Combine(_root, "from")).FullName;
        var picked = Directory.CreateDirectory(Path.Combine(_root, "picked")).FullName;
        var executable = Xemu.XemuPlatform.Current.Executable;
        File.WriteAllText(Path.Combine(from, executable), "exe");
        File.WriteAllText(Path.Combine(from, "eeprom.bin"), "rom");
        File.WriteAllText(Path.Combine(picked, "photo.jpg"), "mine");

        var target = Xemu.XemuFolder.Target(picked);

        Assert.Equal(Path.Combine(picked, "xemu"), target);
        Assert.True(Xemu.XemuFolder.Copy(from, target));
        Assert.True(File.Exists(Path.Combine(target, "eeprom.bin")));
        Assert.True(File.Exists(Path.Combine(from, executable)));
        Assert.False(Xemu.XemuFolder.Copy(from, target));
    }

    [Fact]
    public void Only_a_newer_release_with_an_installer_is_an_update()
    {
        static GitHubRelease Release(string tag, string asset, bool draft = false) =>
            new(tag, default, [new GitHubAsset(asset, new Uri("https://example.invalid/" + asset), 1)], draft);

        GitHubRelease[] releases =
        [
            Release("v0.1.0-beta", "a-setup.exe"),
            Release("v0.2.0-beta", "b-setup.exe"),
            Release("v0.3.0", "only.zip"),
            Release("v0.4.0", "d-setup.exe", draft: true),
        ];

        Assert.Equal(new Version(0, 2, 0), AppUpdater.Newest(releases, "0.1.0")!.Version);
        Assert.Null(AppUpdater.Newest(releases, "0.2.0"));
    }
}
