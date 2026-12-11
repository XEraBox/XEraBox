using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;
using XemuManager.Desktop.Views;

namespace XemuManager.Desktop.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly GameLibrary _library;
    private readonly LibraryWatcher _watcher;
    private readonly GamePlayer _player;
    private readonly CoverStore _covers;
    private readonly GameProfileStore _profiles;
    private readonly UpdateCheck _updates;
    private LibraryFilter _filter = LibraryFilter.All;
    private readonly PathStore _folders;
    private readonly PathStore _files;
    private List<GameCard> _all = [];
    private string? _scannedPaths;   // مسیرهایی که آخرین بار اسکن شدن
    private bool _scanning;
    private bool _scanAgain;

    public LibraryViewModel(LibraryDatabase database, GameLibrary library, LibraryWatcher watcher, IDriveNotifier drives,
        GamePlayer player, CoverStore covers, GameProfileStore profiles, UpdateCheck updates)
    {
        _profiles = profiles;
        _updates = updates;
        _covers = covers;
        _player = player;
        _library = library;
        _watcher = watcher;
        _folders = PathStore.Folders(database);
        _files = PathStore.Files(database);

        // ویندوز از یک thread دیگه خبر می‌ده، ولی صفحه رو فقط از thread اصلی می‌شه عوض کرد
        watcher.Changed += () => MainThread.BeginInvokeOnMainThread(async () => await ScanAsync());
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
            foreach (var card in cards)
                card.CoverImage ??= await _covers.GetAsync(card.Game.TitleId);
        }
        catch (Exception ex)
        {
            // بدون کاور هم برنامه کار می‌کنه
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private string CurrentPaths() => string.Join("|", _folders.Load().Concat(_files.Load()));

    // [ObservableProperty] یعنی: هر وقت مقدارش عوض شد، صفحه خبردار بشه
    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial List<GameCard> Games { get; set; } = [];
    [ObservableProperty] public partial string CountText { get; set; } = "";
    [ObservableProperty] public partial List<FilterChip> Filters { get; set; } = [];
    [ObservableProperty] public partial string EmptyText { get; set; } = "";
    [ObservableProperty] public partial int SortIndex { get; set; }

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
            await Dialogs.AlertAsync("Could not scan your folders", ex.Message);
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
            await Dialogs.AlertAsync("Could not remove the game", ex.Message);
        }
    }

    [RelayCommand]
    private async Task AddGamesAsync()
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = "Choose Xbox game files",
                FileTypes = FileTypes.Of(".iso", ".xiso"),
            };

            var picked = (await FilePicker.Default.PickMultipleAsync(options))?
                .Select(file => file!.FullPath)
                .ToList();
            if (picked is null || picked.Count == 0)
                return;

            // فقط فایل‌هایی که واقعاً بازی Xbox هستن ذخیره می‌شن
            var games = new LibraryScanner<XisoReader>("", new FileListSearchClient(picked)).Scan();
            foreach (var path in games.Keys)
                _files.Add(path);

            await ScanAsync();

            var skipped = picked.Count - games.Count;
            if (skipped > 0)
                await Dialogs.AlertAsync("Some files were skipped",
                    $"{skipped} of {picked.Count} files are not Xbox game images.");
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("Could not add the files", ex.Message);
        }
    }

    // بازیِ انتخاب‌شده رو همراه خودمون می‌بریم صفحه جزئیات
    [RelayCommand]
    private Task OpenDetailsAsync(GameCard? card) => card is null
        ? Task.CompletedTask
        : Shell.Current.GoToAsync(nameof(GameDetailPage), new Dictionary<string, object> { ["game"] = card });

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
        var query = SearchText.Trim();
        var selectedPath = SelectedGame?.Game.FilePath;

        var found = _all
            .Where(card => Matches(card, _filter))
            .Where(card => card.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                           || Path.GetFileName(card.Game.FilePath).Contains(query, StringComparison.OrdinalIgnoreCase)
                           || card.Game.TitleId.Contains(query, StringComparison.OrdinalIgnoreCase));
        Games = Sort(found).ToList();

        CountText = _all.Count == 1 ? "1 game" : $"{_all.Count} games";
        Filters =
        [
            Chip(LibraryFilter.All, $"All {_all.Count}"),
            Chip(LibraryFilter.Favorites, "Favorites"),
            Chip(LibraryFilter.RecentlyPlayed, "Recently played"),
            Chip(LibraryFilter.NeedsAttention, "Needs attention"),
        ];
        EmptyText = EmptyMessage();

        // بعد از اسکن یا جستجو، همون بازی قبلی انتخاب بمونه
        SelectedGame = Games.FirstOrDefault(card => card.Game.FilePath == selectedPath)
                       ?? Games.FirstOrDefault(card => !card.IsMissing);
    }

    private FilterChip Chip(LibraryFilter filter, string text) => new(filter, text, filter == _filter);

    private static bool Matches(GameCard card, LibraryFilter filter) => filter switch
    {
        LibraryFilter.Favorites => card.IsFavorite,
        LibraryFilter.RecentlyPlayed => card.LastPlayed is not null,
        LibraryFilter.NeedsAttention => card.NeedsAttention,
        _ => true,
    };

    // ترتیب گزینه‌ها همونیه که توی Picker نوشته شده
    private IEnumerable<GameCard> Sort(IEnumerable<GameCard> cards) => SortIndex switch
    {
        1 => cards.OrderByDescending(card => card.LastPlayed).ThenBy(card => card.Title),
        2 => cards.OrderByDescending(card => card.AddedAt).ThenBy(card => card.Title),
        _ => cards.OrderBy(card => card.Title),
    };

    private string EmptyMessage()
    {
        if (_all.Count == 0)
            return "No games to show. Click “+ Add games” to pick ISO files, or add a folder in Settings.";
        if (SearchText.Trim().Length > 0)
            return "No games match your search.";

        return _filter switch
        {
            LibraryFilter.Favorites => "No favorites yet. Open a game and click the star.",
            LibraryFilter.RecentlyPlayed => "You haven't played any game yet.",
            LibraryFilter.NeedsAttention => "All your games are fine.",
            _ => "No games to show.",
        };
    }
}
