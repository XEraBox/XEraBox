using Microsoft.Data.Sqlite;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Tests;

/// <summary>Each test gets its own empty folder and database.</summary>
public sealed class LibraryTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("xemu-tests-").FullName;
    private readonly string _games;
    private readonly LibraryDatabase _database;
    private readonly GameLibrary _library;

    public LibraryTests()
    {
        _games = Directory.CreateDirectory(Path.Combine(_root, "games")).FullName;
        _database = new LibraryDatabase(Path.Combine(_root, "test.db"));
        _library = new GameLibrary(_database);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_root, recursive: true);
    }

    private string Game(string name, uint titleId = 0x54540001)
    {
        var path = Path.Combine(_games, name + ".iso");
        FakeXiso.Write(path, name, titleId);
        return path;
    }

    [Fact]
    public void Reads_title_and_id_from_the_disc()
    {
        var game = XisoReader.Read(Game("Racer", 0x43430007));

        Assert.NotNull(game);
        Assert.Equal("Racer", game.Title);
        Assert.Equal("43430007", game.TitleId);
        Assert.Equal(ImageType.Xiso, game.ImageType);
    }

    [Fact]
    public void Finds_games_in_a_folder()
    {
        Game("Racer");
        File.WriteAllText(Path.Combine(_games, "notes.txt"), "not a game");
        PathStore.Folders(_database).Add(_games);

        var found = Assert.Single(_library.Refresh());

        Assert.Equal("Racer", found.Metadata.Title);
    }

    [Fact]
    public void A_deleted_game_is_marked_missing_and_comes_back()
    {
        var path = Game("Racer");
        PathStore.Folders(_database).Add(_games);
        _library.Refresh();

        File.Delete(path);
        Assert.True(Assert.Single(_library.Refresh()).IsMissing);

        Game("Racer");
        Assert.False(Assert.Single(_library.Refresh()).IsMissing);
    }

    [Fact]
    public void A_renamed_game_keeps_the_date_it_was_added()
    {
        var path = Game("Racer");
        PathStore.Folders(_database).Add(_games);
        var added = Assert.Single(_library.Refresh()).AddedAt;

        var renamed = Path.Combine(_games, "Renamed.iso");
        File.Move(path, renamed);
        var game = Assert.Single(_library.Refresh());

        Assert.Equal(renamed, game.Metadata.FilePath);
        Assert.Equal(added, game.AddedAt);
    }

    [Fact]
    public void Only_real_games_can_be_added_one_by_one()
    {
        var game = Game("Racer");
        var junk = Path.Combine(_games, "junk.iso");
        File.WriteAllText(junk, "not a disc image");

        var added = _library.AddFiles([game, junk]);

        Assert.Equal(1, added);
        Assert.Equal([game], PathStore.Files(_database).Load());
    }
}
