namespace XemuManager.Desktop.ViewModels;

public enum LibraryFilter
{
    All,
    Favorites,
    RecentlyPlayed,
    NeedsAttention,
}

// یک دکمه فیلتر بالای لیست
public record FilterChip(LibraryFilter Filter, string Text, bool IsActive)
{
    public bool IsWarning => Filter == LibraryFilter.NeedsAttention;
}
