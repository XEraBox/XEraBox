using XemuManager.Core.Data;

namespace XemuManager.Core.LibraryManager;

/// <summary>A game in the library, as cached in the database.</summary>
public record LibraryGame(XboxMetaData Metadata, long FileSize, long ModifiedAt, bool IsMissing = false, long AddedAt = 0);

/// <summary>
/// The games of the library. <see cref="Load"/> is instant because it only reads the
/// database; <see cref="Refresh"/> looks at the disk and updates the database.
/// </summary>
public class GameLibrary(LibraryDatabase database)
{
    /// <summary>The file types that can hold an Xbox game.</summary>
    public static readonly string[] Extensions = [".iso", ".xiso"];

    private static readonly EnumerationOptions Recursive = new()
    {
        RecurseSubdirectories = true,
    };

    /// <summary>Adds single game files. Files that are not Xbox games are left out.</summary>
    /// <returns>How many of the files were added.</returns>
    public int AddFiles(IEnumerable<string> paths)
    {
        var store = PathStore.Files(database);
        var added = 0;

        foreach (var path in paths.Where(IsGameFile))
        {
            try
            {
                if (XisoReader.Read(path) is null)
                    continue;
            }
            catch (Exception ex) when (IsBrokenFile(ex))
            {
                continue;
            }

            store.Add(path);
            added++;
        }

        return added;
    }

    public List<LibraryGame> Load()
    {
        using var db = database.Open();
        return db.Games
            .OrderBy(g => g.Title)
            .AsEnumerable()
            .Select(g => new LibraryGame(
                new XboxMetaData(PortablePath.Resolve(g.FilePath), g.ImageType, g.TitleId,
                    g.ImageType == ImageType.Xbox360 ? X360Names.Cached(g.TitleId) ?? g.Title : g.Title,
                    g.Region, g.Version, g.DiscNumber),
                g.FileSize,
                g.ModifiedAt,
                g.IsMissing,
                g.AddedAt))
            .ToList();
    }

    /// <summary>
    /// Finds the game files in the saved paths. Only new or changed files are opened.
    /// A game whose file is gone stays in the list, marked as missing. A game whose
    /// folder or file the user removed from the settings is dropped.
    /// </summary>
    public List<LibraryGame> Refresh()
    {
        var folders = PathStore.Folders(database).Load();
        var singles = PathStore.Files(database).Load();
        var cached = Load().ToDictionary(g => g.Metadata.FilePath, StringComparer.OrdinalIgnoreCase);
        var found = new Dictionary<string, LibraryGame>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in FindFiles(folders, singles))
        {
            cached.TryGetValue(path, out var known);
            try
            {
                var file = new FileInfo(path);
                var size = file.Length;
                var modified = file.LastWriteTimeUtc.Ticks;

                if (known is not null && known.FileSize == size && known.ModifiedAt == modified)
                    found[path] = known with { IsMissing = false };
                else if (XisoReader.Read(path) is { } metadata)
                    found[path] = new LibraryGame(metadata, size, modified,
                        AddedAt: known?.AddedAt ?? DateTime.UtcNow.Ticks);
            }
            catch (Exception ex) when (IsBrokenFile(ex))
            {
                // A broken or locked file is skipped. If we knew it already, keep what we knew.
                if (known is not null)
                    found[path] = known with { IsMissing = false };
            }
        }

        var newGames = found.Values.Where(g => !cached.ContainsKey(g.Metadata.FilePath)).ToList();

        foreach (var (path, game) in cached)
        {
            if (found.ContainsKey(path) || File.Exists(path) || !IsInLibrary(path, folders, singles))
                continue;

            // The same game showed up somewhere else: it was moved or renamed, not lost
            if (newGames.FirstOrDefault(g => IsSameGame(g, game)) is { } moved)
            {
                // It keeps the date it was first added
                found[moved.Metadata.FilePath] = moved with { AddedAt = game.AddedAt };
                continue;
            }

            found[path] = game with { IsMissing = true };
        }

        Save(found.Values);
        return Load();
    }

    /// <summary>Forgets one game, for a missing game the user doesn't want to see anymore.</summary>
    public void Remove(string filePath)
    {
        PathStore.Files(database).Remove(filePath);

        using var db = database.Open();
        var stored = PortablePath.Store(filePath);
        db.Games.RemoveRange(db.Games.Where(g => g.FilePath == filePath || g.FilePath == stored));
        db.SaveChanges();
    }

    /// <summary>True if a scanned folder holds this file, so a scan would find it again.</summary>
    public bool IsInFolder(string filePath) =>
        IsInLibrary(filePath, PathStore.Folders(database).Load(), []);

    // What reading a damaged or locked file can throw
    private static bool IsBrokenFile(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or OverflowException;

    private static bool IsSameGame(LibraryGame a, LibraryGame b) =>
        a.Metadata.TitleId == b.Metadata.TitleId &&
        a.Metadata.DiscNumber == b.Metadata.DiscNumber &&
        a.FileSize == b.FileSize;

    private static bool IsInLibrary(string path, List<string> folders, List<string> singles) =>
        singles.Contains(path, StringComparer.OrdinalIgnoreCase) ||
        folders.Any(folder => path.StartsWith(
            Path.TrimEndingDirectorySeparator(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase));

    public static bool IsGameFile(string path) =>
        Extensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> FindFiles(List<string> folders, List<string> singles)
    {
        var inFolders = folders.SelectMany(FindInFolder);
        var added = singles.Where(File.Exists).Where(IsGameFile);

        return inFolders.Concat(added).Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static List<string> FindInFolder(string folder)
    {
        try
        {
            return Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, "*", Recursive).Where(IsGameFile).ToList()
                : [];
        }
        catch (IOException)
        {
            // The drive was unplugged while we were reading it
            return [];
        }
    }

    private void Save(IEnumerable<LibraryGame> games)
    {
        using var db = database.Open();
        // A transaction: either the whole new list is saved, or nothing changes.
        using var transaction = db.Database.BeginTransaction();

        db.Games.RemoveRange(db.Games);
        db.SaveChanges();

        db.Games.AddRange(games.Select(entry => new GameEntry
        {
            FilePath = PortablePath.Store(entry.Metadata.FilePath),
            Title = entry.Metadata.Title,
            TitleId = entry.Metadata.TitleId,
            ImageType = entry.Metadata.ImageType,
            Region = entry.Metadata.Region,
            Version = entry.Metadata.Version,
            DiscNumber = entry.Metadata.DiscNumber,
            FileSize = entry.FileSize,
            ModifiedAt = entry.ModifiedAt,
            IsMissing = entry.IsMissing,
            AddedAt = entry.AddedAt,
        }));
        db.SaveChanges();

        transaction.Commit();
    }
}
