using System.ComponentModel;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Desktop.ViewModels;

// اطلاعاتی که یک کارت روی صفحه لازم داره
public record GameCard(XboxMetaData Game, string Title, string ShortName, string Region, string Info, Color Cover,
    bool IsMissing) : INotifyPropertyChanged
{
    private bool _isSelected;
    private string? _coverImage;

    // مسیر عکس کاور؛ تا وقتی نداریم، همون جلد رنگی دیده می‌شه
    public string? CoverImage
    {
        get => _coverImage;
        set
        {
            if (_coverImage == value)
                return;
            _coverImage = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CoverImage)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasCover)));
        }
    }

    public bool HasCover => CoverImage is not null;

    public event PropertyChangedEventHandler? PropertyChanged;

    // کارت انتخاب‌شده دورش خط سبز می‌گیره
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    private static readonly string[] CoverColors =
        ["#2D5A3D", "#B8561E", "#1F3F73", "#7A4A1D", "#6B1D1D", "#1F5F7A", "#3F3A82", "#7A2E58"];

    public string Summary => $"{Region} · {Info}";

    // برای فیلتر و مرتب‌سازی
    public long AddedAt { get; init; }
    public bool IsFavorite { get; set; }
    public DateTime? LastPlayed { get; set; }

    // فایلش پیدا نمی‌شه، یا فرمتی داره که xemu اجراش نمی‌کنه
    public bool NeedsAttention => IsMissing || Game.ImageType != ImageType.Xiso;

    // جلدِ بازیِ گم‌شده کم‌رنگ می‌شه
    public double CoverOpacity => IsMissing ? 0.35 : 1;

    public static GameCard From(LibraryGame entry)
    {
        var game = entry.Metadata;
        var title = string.IsNullOrWhiteSpace(game.Title)
            ? Path.GetFileNameWithoutExtension(game.FilePath)
            : game.Title;

        var gigabytes = entry.FileSize / 1_073_741_824.0;

        // از روی Title ID یک رنگ ثابت برای جلد انتخاب می‌کنیم
        var color = CoverColors[(int)((uint)game.TitleId.GetHashCode() % CoverColors.Length)];

        return new GameCard(game, title, title.ToUpperInvariant(), RegionName(game.Region),
            entry.IsMissing ? "Not found" : $"{gigabytes:0.0} GB", Color.FromArgb(color), entry.IsMissing)
        {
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
