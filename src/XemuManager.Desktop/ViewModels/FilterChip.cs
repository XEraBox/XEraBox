using XemuManager.Core.LibraryManager;

namespace XemuManager.Desktop.ViewModels;

// یک دکمه فیلتر بالای لیست
public record FilterChip(LibraryFilter Filter, string Text, bool IsActive)
{
    public bool IsWarning => Filter == LibraryFilter.NeedsAttention;
}
