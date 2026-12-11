using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Tests;

public class LibraryQueryTests
{
    private record Item(string Title, bool IsFavorite = false, DateTime? LastPlayed = null,
        long AddedAt = 0, bool NeedsAttention = false) : ILibraryItem
    {
        public string FilePath => Title + ".iso";
        public string TitleId => "00000000";
    }

    private static readonly Item[] Games =
    [
        new("Beta", IsFavorite: true, AddedAt: 1),
        new("Alpha", LastPlayed: new DateTime(2026, 1, 1), AddedAt: 2),
        new("Gamma", NeedsAttention: true, AddedAt: 3),
    ];

    private static string[] Titles(LibraryFilter filter = LibraryFilter.All, string search = "",
        LibrarySort sort = LibrarySort.Title) =>
        LibraryQuery.Apply(Games, filter, search, sort).Select(g => g.Title).ToArray();

    [Theory]
    [InlineData(LibraryFilter.Favorites, "Beta")]
    [InlineData(LibraryFilter.RecentlyPlayed, "Alpha")]
    [InlineData(LibraryFilter.NeedsAttention, "Gamma")]
    public void Filters(LibraryFilter filter, string expected) =>
        Assert.Equal([expected], Titles(filter));

    [Fact]
    public void Search_ignores_case_and_spaces_around() =>
        Assert.Equal(["Gamma"], Titles(search: "  gAm "));

    [Fact]
    public void Sorts_by_title() =>
        Assert.Equal(["Alpha", "Beta", "Gamma"], Titles());

    [Fact]
    public void Newest_first_when_sorted_by_date_added() =>
        Assert.Equal(["Gamma", "Alpha", "Beta"], Titles(sort: LibrarySort.DateAdded));
}
