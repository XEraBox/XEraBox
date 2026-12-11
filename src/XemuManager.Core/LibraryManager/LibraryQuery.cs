namespace XemuManager.Core.LibraryManager;

public enum LibraryFilter
{
    All,
    Favorites,
    RecentlyPlayed,
    NeedsAttention,
}

public enum LibrarySort
{
    Title,
    LastPlayed,
    DateAdded,
}

/// <summary>What a game needs to be filtered, searched and sorted.</summary>
public interface ILibraryItem
{
    string Title { get; }
    string FilePath { get; }
    string TitleId { get; }
    bool IsFavorite { get; }
    DateTime? LastPlayed { get; }
    long AddedAt { get; }
    bool NeedsAttention { get; }
}

/// <summary>Which games the library shows, and in what order.</summary>
public static class LibraryQuery
{
    public static List<T> Apply<T>(IEnumerable<T> games, LibraryFilter filter, string search, LibrarySort sort)
        where T : ILibraryItem
    {
        var query = search.Trim();
        var found = games
            .Where(game => Matches(game, filter))
            .Where(game => Contains(game.Title, query)
                           || Contains(Path.GetFileName(game.FilePath), query)
                           || Contains(game.TitleId, query));

        var sorted = sort switch
        {
            LibrarySort.LastPlayed => found.OrderByDescending(g => g.LastPlayed).ThenBy(g => g.Title),
            LibrarySort.DateAdded => found.OrderByDescending(g => g.AddedAt).ThenBy(g => g.Title),
            _ => found.OrderBy(g => g.Title),
        };
        return sorted.ToList();
    }

    private static bool Matches(ILibraryItem game, LibraryFilter filter) => filter switch
    {
        LibraryFilter.Favorites => game.IsFavorite,
        LibraryFilter.RecentlyPlayed => game.LastPlayed is not null,
        LibraryFilter.NeedsAttention => game.NeedsAttention,
        _ => true,
    };

    private static bool Contains(string text, string query) =>
        text.Contains(query, StringComparison.OrdinalIgnoreCase);
}
