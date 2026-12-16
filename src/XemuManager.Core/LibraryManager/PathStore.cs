using XemuManager.Core.Data;

namespace XemuManager.Core.LibraryManager;

/// <summary>
/// The list of paths of one kind: game folders, single game files, or a system file.
/// </summary>
public class PathStore(LibraryDatabase database, string kind)
{
    public const string FolderKind = "folder";
    public const string FileKind = "file";

    /// <summary>Folders that are scanned for games.</summary>
    public static PathStore Folders(LibraryDatabase database) => new(database, FolderKind);

    /// <summary>Game files the user added one by one.</summary>
    public static PathStore Files(LibraryDatabase database) => new(database, FileKind);

    public List<string> Load()
    {
        using var db = database.Open();
        return db.Paths.Where(p => p.Kind == kind).Select(p => p.Path)
            .AsEnumerable()
            .Select(PortablePath.Resolve)
            .ToList();
    }

    /// <returns>The saved path, for kinds that only have one (the system files).</returns>
    public string? First() => Load().FirstOrDefault();

    public void Add(string path)
    {
        path = PortablePath.Store(path);
        using var db = database.Open();
        if (db.Paths.Any(p => p.Kind == kind && p.Path == path))
            return;

        db.Paths.Add(new SavedPath { Path = path, Kind = kind });
        db.SaveChanges();
    }

    public void Remove(string path)
    {
        using var db = database.Open();
        var stored = PortablePath.Store(path);
        db.Paths.RemoveRange(db.Paths.Where(p => p.Kind == kind && (p.Path == path || p.Path == stored)));
        db.SaveChanges();
    }

    /// <summary>Replaces the whole list with one path.</summary>
    public void Set(string path)
    {
        using var db = database.Open();
        db.Paths.RemoveRange(db.Paths.Where(p => p.Kind == kind));
        db.SaveChanges();
        db.Paths.Add(new SavedPath { Path = PortablePath.Store(path), Kind = kind });
        db.SaveChanges();
    }
}
