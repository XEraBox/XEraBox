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
    private readonly PathStore _folders;
    private readonly PathStore _files;
    private List<GameCard> _all = [];
    private string? _scannedPaths;   // مسیرهایی که آخرین بار اسکن شدن
    private bool _scanning;
    private bool _scanAgain;

    public LibraryViewModel(LibraryDatabase database, GameLibrary library, LibraryWatcher watcher, IDriveNotifier drives,
        GamePlayer player)
    {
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
    }

    private string CurrentPaths() => string.Join("|", _folders.Load().Concat(_files.Load()));

    // [ObservableProperty] یعنی: هر وقت مقدارش عوض شد، صفحه خبردار بشه
    [ObservableProperty] public partial string SearchText { get; set; } = "";
    [ObservableProperty] public partial List<GameCard> Games { get; set; } = [];
    [ObservableProperty] public partial string CountText { get; set; } = "";
    [ObservableProperty] public partial string AllText { get; set; } = "All";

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
        _library.Remove(card.Game.FilePath);
        await ScanAsync();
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
    private Task PlayAsync(GameCard? card) =>
        card is null ? Task.CompletedTask : _player.PlayAsync(card.Game);

    private static List<GameCard> ToCards(IEnumerable<LibraryGame> games) =>
        games.Select(GameCard.From).OrderBy(card => card.Title).ToList();

    // لیست رو با توجه به متن جستجو آماده می‌کنه
    private void ShowGames()
    {
        var query = SearchText.Trim();
        var selectedPath = SelectedGame?.Game.FilePath;
        Games = _all
            .Where(card => card.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                           || Path.GetFileName(card.Game.FilePath).Contains(query, StringComparison.OrdinalIgnoreCase)
                           || card.Game.TitleId.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        CountText = _all.Count == 1 ? "1 game" : $"{_all.Count} games";
        AllText = $"All {_all.Count}";
        // بعد از اسکن یا جستجو، همون بازی قبلی انتخاب بمونه
        SelectedGame = Games.FirstOrDefault(card => card.Game.FilePath == selectedPath)
                       ?? Games.FirstOrDefault(card => !card.IsMissing);
    }
}
