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
        databasePath ??= Path.Combine(AppPaths.Data, "xemumanager.db");
        var directory = Path.GetDirectoryName(databasePath)!;
        Directory.CreateDirectory(directory);

        _options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString())
            .Options;

        using (var db = Open())
            db.Database.Migrate();

        ImportOldDatabase(Path.Combine(directory, "library.db"));
        MakePathsPortable();
    }

    /// <summary>A new context. Use it for one job, then dispose it.</summary>
    public LibraryDbContext Open() => new(_options);

    // Paths saved as full paths by an older version
    private void MakePathsPortable()
    {
        using var db = Open();
        var old = db.Paths.AsEnumerable()
            .Where(p => PortablePath.Store(p.Path) != p.Path)
            .ToList();
        if (old.Count == 0)
            return;

        // The path is part of the key, so the row is replaced
        db.Paths.RemoveRange(old);
        db.SaveChanges();
        db.ChangeTracker.Clear();
        db.Paths.AddRange(old.Select(p => new SavedPath { Path = PortablePath.Store(p.Path), Kind = p.Kind }));
        db.SaveChanges();
    }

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
