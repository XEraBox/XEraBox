using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using XemuManager.Core.Input;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

/// <summary>One button symbol in the hint bar: a picture of the button, or keyboard text when there is no pad.</summary>
public record Glyph(IImage? Image, string Text)
{
    public bool HasImage => Image is not null;
    public bool IsKey => Image is null;
}

/// <summary>
/// The couch screen: big covers, one row, everything reachable with a pad. It shows the buttons of the pad
/// that is plugged in (Xbox, PlayStation or Switch) unless Settings says to always show one kind,
/// and the keyboard keys when there is no pad.
/// </summary>
public partial class BigPictureViewModel : ObservableObject
{
    private static readonly Dictionary<string, IImage> Cache = [];

    private static IImage Load(string set, string name)
    {
        var key = set + "/" + name;
        if (!Cache.TryGetValue(key, out var image))
            Cache[key] = image = new Bitmap(AssetLoader.Open(new Uri($"avares://XEraBox/Assets/Glyphs/{key}.png")));
        return image;
    }

    private static Glyph Make(string? set, string name, string keyboardText) =>
        set is null ? new Glyph(null, keyboardText) : new Glyph(Load(set, name), "");

public LibraryViewModel Library { get; }

    [ObservableProperty] public partial PadKind Kind { get; set; } = PadKind.None;

    private string? Set => PadGlyphs.SetFor(Kind, GlyphChoice);

    /// <summary>Settings: 0 follow the pad, 1 Xbox, 2 PlayStation, 3 Switch.</summary>
    public int GlyphChoice => int.TryParse(AppSettings.Get("glyphs", "0"), out var c) ? c : 0;

    public Glyph Confirm => Make(Set, "south", "Enter");
    public Glyph Back => Make(Set, "east", "Esc");
    public Glyph Favorite => Make(Set, "west", "F");
    public Glyph PreviousTab => Make(Set, "lb", "PgUp");
    public Glyph NextTab => Make(Set, "rb", "PgDn");

    /// <summary>Call when the pad or the choice in Settings changed.</summary>
    public void RefreshGlyphs()
    {
        OnPropertyChanged(nameof(Confirm));
        OnPropertyChanged(nameof(Back));
        OnPropertyChanged(nameof(Favorite));
        OnPropertyChanged(nameof(PreviousTab));
        OnPropertyChanged(nameof(NextTab));
    }

    public BigPictureViewModel(LibraryViewModel library) => Library = library;

    partial void OnKindChanged(PadKind value) => RefreshGlyphs();
}
