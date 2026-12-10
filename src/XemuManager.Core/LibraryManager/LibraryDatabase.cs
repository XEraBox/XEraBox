using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using XemuManager.Core.Data;

namespace XemuManager.Core.LibraryManager;

/// <summary>
/// The SQLite file that keeps the library. Creating it applies any new migrations.
/// </summary>
public class LibraryDatabase
{
    private readonly DbContextOptions<LibraryDbContext> _options;

    public LibraryDatabase(string? databasePath = null)
    {
        databasePath ??= Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "XemuManager",
            "xemumanager.db");
        var directory = Path.GetDirectoryName(databasePath)!;
        Directory.CreateDirectory(directory);

        _options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString())
            .Options;

        using (var db = Open())
            db.Database.Migrate();

        ImportOldDatabase(Path.Combine(directory, "library.db"));
    }

    /// <summary>A new context. Use it for one job, then dispose it.</summary>
    public LibraryDbContext Open() => new(_options);

    /// <summary>
    /// Copies the paths from the database made before Entity Framework, once.
    /// The old file is renamed, not deleted.
    /// </summary>
    private void ImportOldDatabase(string oldPath)
    {
        if (!File.Exists(oldPath))
            return;

        var connectionString = new SqliteConnectionStringBuilder { DataSource = oldPath, Pooling = false }.ToString();
        using (var connection = new SqliteConnection(connectionString))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Path, Kind FROM Paths";
            using var reader = command.ExecuteReader();
            while (reader.Read())
                new PathStore(this, reader.GetString(1)).Add(reader.GetString(0));
        }

        File.Move(oldPath, oldPath + ".bak", overwrite: true);
    }
}
