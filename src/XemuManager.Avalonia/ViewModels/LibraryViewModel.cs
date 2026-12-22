using XemuManager.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;
using Avalonia.Threading;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly GameLibrary _library;
    private readonly LibraryWatcher _watcher;
    private readonly GamePlayer _player;
    private readonly CoverStore _covers;
    private readonly X360Names _names;
    private readonly GameProfileStore _profiles;
    private readonly Navigator _navigator;
    private readonly IFilePicker _picker;
    private readonly UpdateCheck _updates;
    private LibraryFilter _filter = LibraryFilter.All;
    private readonly PathStore _folders;
    private readonly PathStore _files;
    private List<GameCard> _all = [];
    private string? _scannedPaths;   // مسیرهایی که آخرین بار اسکن شدن
    private bool _scanning;
    private bool _scanAgain;

    public LibraryViewModel(LibraryDatabase database, GameLibrary library, LibraryWatcher watcher, IDriveNotifier drives,
        GamePlayer player, CoverStore covers, GameProfileStore profiles, UpdateCheck updates,
        Navigator navigator, IFilePicker picker, X360Names names)
    {
        _navigator = navigator;
        _picker = picker;
        _profiles = profiles;
        _updates = updates;
        _covers = covers;
        _names = names;
        _player = player;
        _library = library;
        _watcher = watcher;
        _folders = PathStore.Folders(database);
        _files = PathStore.Files(database);

        // ویندوز از یک thread دیگه خبر می‌ده، ولی صفحه رو فقط از thread اصلی می‌شه عوض کرد
        watcher.Changed += () => Dispatcher.UIThread.Post(async () => await ScanAsync());
        drives.Start();
    }

    // وقتی صفحه دیده می‌شه: فقط اگه مسیرها توی Settings عوض شده باشن اسکن کن
    public async Task AppearAsync()
    {
        if (CurrentPaths() != _scannedPaths)
            await ScanAsync();
        else
            RefreshProfiles();   // شاید توی صفحه جزئیات ستاره خورده باشه

        _ = _updates.RunOnceAsync();
    }

    // علاقه‌مندی و آخرین بازی رو از دیتابیس روی کارت‌ها می‌ذاره
    private void ApplyProfiles(List<GameCard> cards)
    {
        var saved = _profiles.LoadAll();
        foreach (var card in cards)
        {
            saved.TryGetValue(GameProfileStore.KeyOf(card.Game), out var profile);
            card.IsFavorite = profile?.IsFavorite ?? false;
            card.LastPlayed = profile?.LastPlayedUtc;
        }
    }

    private void RefreshProfiles()
    {
        ApplyProfiles(_all);
        ShowGames();
    }

    // کاورهایی که نداریم رو یکی‌یکی می‌گیره؛ هر کدوم رسید، کارتش به‌روز می‌شه
    private async Task LoadCoversAsync(List<GameCard> cards)
    {
        try
        {
            // Xbox 360 discs have no readable name: ask for it by title ID, then show the library again
            var named = false;
            foreach (var card in cards.Where(c => c.Game.IsXbox360 && X360Names.Cached(c.Game.TitleId) is null))
                named |= await _names.GetAsync(card.Game.TitleId) is not null;

            foreach (var card in cards)
                card.CoverImage ??= await _covers.GetAsync(card.Game.TitleId, card.Game.IsXbox360);

            if (named)
            {
                var covered = cards.ToDictionary(c => c.Game.FilePath, c => c.CoverImage);
                _all = await Task.Run(() => ToCards(_library.Load()));
                foreach (var card in _all)
                    card.CoverImage ??= covered.GetValueOrDefault(card.Game.FilePath);
                ShowGames();
            }
        }
        catch (Exception ex)
        {
            // بدون کاور هم برنامه کار می‌کنه
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    // زبان هم جزوشه: اگه عوض شد، کارت‌ها باید دوباره ساخته بشن
    private string CurrentPaths() =>
        string.Join("|", _folders.Load().Concat(_files.Load()).Prepend(Loc.Current.Code));

    public List<string> SortNames =>
        [Loc.T("Library.SortTitle"), Loc.T("Library.SortPlayed"), Loc.T("Library.SortAdded")];

    // [ObservableProperty] یعنی: هر وقت مقدارش عوض شد، صفحه خبردار بشه
    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial List<GameCard> Games { get; set; } = [];

    public bool IsEmpty => Games.Count == 0;
    [ObservableProperty] public partial string CountText { get; set; } = "";
    [ObservableProperty] public partial List<FilterChip> Filters { get; set; } = [];
    [ObservableProperty] public partial string EmptyText { get; set; } = "";
    [ObservableProperty] public partial int SortIndex { get; set; }

    // Cover size, in percent (like the zoom of Xenia Manager). Kept between runs.
    [ObservableProperty] public partial double CoverZoom { get; set; } = ReadZoom();
    public double CardW => 146 * CoverZoom / 100;
    public double CardH => 205 * CoverZoom / 100;

    private static double ReadZoom() =>
        double.TryParse(AppSettings.Get("coverZoom", "100"), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var zoom) ? Math.Clamp(zoom, 60, 180) : 100;

    partial void OnCoverZoomChanged(double value)
    {
        OnPropertyChanged(nameof(CardW));
        OnPropertyChanged(nameof(CardH));
        AppSettings.Set("coverZoom", Math.Round(value).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    partial void OnSortIndexChanged(int value) => ShowGames();

    [RelayCommand]
    private void SetFilter(FilterChip chip)
    {
        _filter = chip.Filter;
        ShowGames();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    public partial GameCard? SelectedGame { get; set; }

    public bool HasSelection => SelectedGame is not null;

    // فقط یک کارت در هر لحظه انتخاب‌شده‌ست
    partial void OnSelectedGameChanged(GameCard? oldValue, GameCard? newValue)
    {
        if (oldValue is not null)
            oldValue.IsSelected = false;
        if (newValue is not null)
            newValue.IsSelected = true;
    }

    [RelayCommand]
    private void Select(GameCard card) => SelectedGame = card;

    /// <summary>Big Picture: the next (+1) or previous (-1) of All, Favorites, Recent.</summary>
    public void CycleFilter(int step)
    {
        var tabs = Filters.Where(f => !f.IsWarning).ToList();
        if (tabs.Count == 0)
            return;
        var now = Math.Max(0, tabs.FindIndex(f => f.IsActive));
        SetFilter(tabs[(now + step + tabs.Count) % tabs.Count]);
    }

    /// <summary>Star or unstar the chosen game.</summary>
    public void ToggleFavorite(GameCard? card)
    {
        if (card is null)
            return;
        var profile = _profiles.Load(GameProfileStore.KeyOf(card.Game));
        profile.IsFavorite = !profile.IsFavorite;
        _profiles.Save(profile);
        card.IsFavorite = profile.IsFavorite;
        ShowGames();
    }

    // خود Toolkit این متد رو صدا می‌زنه وقتی SearchText عوض بشه
    partial void OnSearchTextChanged(string value) => ShowGames();

    // [RelayCommand] از این متد یک ScanCommand می‌سازه که دکمه بهش وصل می‌شه
    [RelayCommand]
    private async Task ScanAsync()
    {
        // دو تا اسکن هم‌زمان نه؛ اگه وسط کار خبر جدیدی اومد، بعدش یک بار دیگه
        if (_scanning)
        {
            _scanAgain = true;
            return;
        }

        _scanning = true;
        try
        {
            // ۱. اول چیزی که توی دیتابیس هست رو فوری نشون بده
            _all = await Task.Run(() => ToCards(_library.Load()));
            ShowGames();

            // ۲. بعد دیسک رو بگرد و دیتابیس رو به‌روز کن
            do
            {
                _scanAgain = false;
                _scannedPaths = CurrentPaths();
                // از این به بعد هر تغییری توی این مسیرها خودش خبر داده می‌شه
                _watcher.Watch(_folders.Load(), _files.Load());

                _all = await Task.Run(() => ToCards(_library.Refresh()));
                ShowGames();
            } while (_scanAgain);

            // منتظرش نمی‌مونیم، تا برنامه معطل اینترنت نشه
            _ = LoadCoversAsync(_all);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(ex.ToString());
            await Dialogs.AlertAsync(Loc.T("Library.ScanFailed"), ex.Message);
        }
        finally
        {
            _scanning = false;
        }
    }

    // فقط برای بازی‌ای که پیدا نمی‌شه؛ فایلی از روی دیسک پاک نمی‌کنه
    [RelayCommand]
    private async Task RemoveGameAsync(GameCard card)
    {
        try
        {
            _library.Remove(card.Game.FilePath);
            await ScanAsync();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Library.RemoveFailed"), ex.Message);
        }
    }

    [RelayCommand]
    private async Task AddGamesAsync()
    {
        try
        {
            var picked = (await _picker.PickFilesAsync(Loc.T("Library.PickTitle"), true, GameLibrary.Extensions))
                .ToList();
            if (picked.Count == 0)
                return;

            // فقط فایل‌هایی که واقعاً بازی Xbox هستن ذخیره می‌شن
            var added = _library.AddFiles(picked);

            await ScanAsync();

            var skipped = picked.Count - added;
            if (skipped > 0)
                await Dialogs.AlertAsync(Loc.T("Library.SkippedTitle"),
                    Loc.T("Library.SkippedMessage", skipped, picked.Count));
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Library.AddFailed"), ex.Message);
        }
    }

    // بازیِ انتخاب‌شده رو همراه خودمون می‌بریم صفحه جزئیات
    [RelayCommand]
    private void OpenDetails(GameCard? card)
    {
        if (card is not null)
            _navigator.OpenDetails(card);
    }

    [RelayCommand]
    private async Task PlayAsync(GameCard? card)
    {
        if (card is null)
            return;

        await _player.PlayAsync(card.Game);
        RefreshProfiles();
    }

    private List<GameCard> ToCards(IEnumerable<LibraryGame> games)
    {
        var cards = games.Select(game =>
            {
                var card = GameCard.From(game);
                card.CoverImage = _covers.Find(card.Game.TitleId);
                return card;
            })
            .ToList();
        ApplyProfiles(cards);
        return cards;
    }

    // لیست رو با توجه به فیلتر، متن جستجو و مرتب‌سازی آماده می‌کنه
    private void ShowGames()
    {
        var selectedPath = SelectedGame?.Game.FilePath;

        // خود فیلتر و مرتب‌سازی توی Core هست (LibraryQuery) تا بشه تستش کرد.
        // ترتیب LibrarySort همون ترتیب گزینه‌های Picker ـه
        Games = LibraryQuery.Apply(_all, _filter, SearchText, (LibrarySort)Math.Max(SortIndex, 0));
        for (var i = 0; i < Games.Count; i++)
            Games[i].Index = i;

        CountText = _all.Count == 1 ? Loc.T("Library.OneGame") : Loc.T("Library.ManyGames", _all.Count);
        Filters =
        [
            Chip(LibraryFilter.All, Loc.T("Library.FilterAll", _all.Count)),
            Chip(LibraryFilter.Favorites, Loc.T("Library.FilterFavorites")),
            Chip(LibraryFilter.RecentlyPlayed, Loc.T("Library.FilterRecent")),
            Chip(LibraryFilter.NeedsAttention, Loc.T("Library.FilterAttention")),
        ];
        EmptyText = EmptyMessage();

        // بعد از اسکن یا جستجو، همون بازی قبلی انتخاب بمونه
        SelectedGame = Games.FirstOrDefault(card => card.Game.FilePath == selectedPath)
                       ?? Games.FirstOrDefault(card => !card.IsMissing);
    }

    private FilterChip Chip(LibraryFilter filter, string text) => new(filter, text, filter == _filter);

    private string EmptyMessage()
    {
        if (_all.Count == 0)
            return Loc.T("Library.Empty");
        if (SearchText.Trim().Length > 0)
            return Loc.T("Library.NoMatch");

        return _filter switch
        {
            LibraryFilter.Favorites => Loc.T("Library.NoFavorites"),
            LibraryFilter.RecentlyPlayed => Loc.T("Library.NoRecent"),
            LibraryFilter.NeedsAttention => Loc.T("Library.AllFine"),
            _ => Loc.T("Library.NoGames"),
        };
    }
}
