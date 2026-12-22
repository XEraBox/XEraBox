using XemuManager.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using Avalonia.Media;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Ui.ViewModels;

// اطلاعاتی که یک کارت روی صفحه لازم داره
public partial class GameCard : ObservableObject, ILibraryItem
{
    private static readonly string[] CoverColors =
        ["#2D5A3D", "#B8561E", "#1F3F73", "#7A4A1D", "#6B1D1D", "#1F5F7A", "#3F3A82", "#7A2E58"];

    public required XboxMetaData Game { get; init; }
    public required string Title { get; init; }
    public required string Region { get; init; }
    public required string Info { get; init; }
    public required IBrush Cover { get; init; }

    // position in the list, so cards appear one after another
    public int Index { get; set; }
    public bool IsMissing { get; init; }

    // برای فیلتر و مرتب‌سازی
    public long AddedAt { get; init; }
    public bool IsFavorite { get; set; }
    public DateTime? LastPlayed { get; set; }

    // مسیر عکس کاور؛ تا وقتی نداریم، همون جلد رنگی دیده می‌شه
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCover))]
    [NotifyPropertyChangedFor(nameof(NoCover))]
    public partial string? CoverImage { get; set; }

    // کارت انتخاب‌شده دورش خط سبز می‌گیره
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public bool HasCover => CoverImage is not null;
    public bool NoCover => CoverImage is null;
    public bool IsXbox360 => Game.IsXbox360;
    public string ConsoleName => Game.IsXbox360 ? "XBOX 360" : "XBOX";
    public string ShortName => Title.ToUpperInvariant();
    public string Summary => $"{Region} · {Info}";
    public string FilePath => Game.FilePath;
    public string TitleId => Game.TitleId;

    // جلدِ بازیِ گم‌شده کم‌رنگ می‌شه
    public double CoverOpacity => IsMissing ? 0.35 : 1;

    // فایلش پیدا نمی‌شه، یا فرمتی داره که xemu اجراش نمی‌کنه
    public bool NeedsAttention => IsMissing || Game.ImageType != ImageType.Xiso;

    public static GameCard From(LibraryGame entry)
    {
        var game = entry.Metadata;
        var gigabytes = entry.FileSize / 1_073_741_824.0;

        // از روی Title ID یک رنگ ثابت برای جلد انتخاب می‌کنیم
        var color = CoverColors[(int)((uint)game.TitleId.GetHashCode() % CoverColors.Length)];

        return new GameCard
        {
            Game = game,
            Title = string.IsNullOrWhiteSpace(game.Title)
                ? Path.GetFileNameWithoutExtension(game.FilePath)
                : game.Title,
            Region = RegionName(game.Region),
            Info = entry.IsMissing ? Loc.T("Library.NotFound") : $"{gigabytes:0.0} GB",
            Cover = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(color)),
            IsMissing = entry.IsMissing,
            AddedAt = entry.AddedAt,
        };
    }

    private static string RegionName(GameRegion region)
    {
        if (region.HasFlag(GameRegion.NorthAmerica)) return "NTSC-U";
        if (region.HasFlag(GameRegion.Japan)) return "NTSC-J";
        if (region.HasFlag(GameRegion.RestOfWorld)) return "PAL";
        return "";
    }
}
