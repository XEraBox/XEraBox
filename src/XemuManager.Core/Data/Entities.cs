using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Data;

// Each class is one table; each property is one column.

/// <summary>A path the user added: a game folder, a game file or a system file.</summary>
public class SavedPath
{
    public required string Path { get; set; }
    public required string Kind { get; set; }
}

/// <summary>A game found on disk, cached so the library opens instantly.</summary>
public class GameEntry
{
    public required string FilePath { get; set; }
    public required string Title { get; set; }
    public required string TitleId { get; set; }
    public ImageType ImageType { get; set; }
    public GameRegion Region { get; set; }
    public uint Version { get; set; }
    public int DiscNumber { get; set; }
    public long FileSize { get; set; }
    public long ModifiedAt { get; set; }
    /// <summary>The file wasn't there the last time we looked (deleted, or drive unplugged).</summary>
    public bool IsMissing { get; set; }
    /// <summary>When the game first showed up in the library (UTC ticks).</summary>
    public long AddedAt { get; set; }
}

/// <summary>What the user did with one game.</summary>
public class GameProfile
{
    public required string Key { get; set; }
    public bool UseGlobal { get; set; } = true;
    public string? SettingsJson { get; set; }
    public bool IsFavorite { get; set; }
    public long PlayedSeconds { get; set; }
    public DateTime? LastPlayedUtc { get; set; }
}
