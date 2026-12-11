using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.Data;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;

namespace XemuManager.Desktop.ViewModels;

// IQueryAttributable یعنی: وقتی میایم این صفحه، می‌تونیم بهش اطلاعات بفرستیم
public partial class GameDetailViewModel(
    GameProfileStore profiles, XemuConfig config, GameLibrary library, GamePlayer player, IFolderOpener folders,
    CoverStore covers)
    : ObservableObject, IQueryAttributable
{
    private GameProfile? _profile;
    private GameSettings _settings = new();

    [ObservableProperty] public partial GameCard? Game { get; set; }
    [ObservableProperty] public partial List<SettingSection> Sections { get; set; } = [];
    [ObservableProperty] public partial string PlayTimeText { get; set; } = "";
    [ObservableProperty] public partial string LastPlayedText { get; set; } = "";
    [ObservableProperty] public partial string FavoriteText { get; set; } = "☆";
    [ObservableProperty] public partial string SaveText { get; set; } = "Save changes";
    [ObservableProperty] public partial bool HasCustomCover { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesOwnSettings))]
    public partial bool UseGlobal { get; set; } = true;

    // وقتی تنظیمات عمومی روشنه، بقیه کادرها غیرفعالن
    public bool UsesOwnSettings => !UseGlobal;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("game", out var value) && value is GameCard game)
            Load(game);
    }

    private void Load(GameCard game)
    {
        Game = game;
        _profile = profiles.Load(GameProfileStore.KeyOf(game.Game));
        UseGlobal = _profile.UseGlobal;
        SaveText = "Save changes";
        HasCustomCover = covers.HasCustom(game.Game.TitleId);
        ShowSettings(GameProfileStore.SettingsOf(_profile) ?? ReadGlobal());
        ShowStats();
    }

    // اگه بازی هنوز تنظیم خودش رو نداره، از تنظیمات عمومی شروع می‌کنیم
    private GameSettings ReadGlobal()
    {
        try
        {
            return config.ReadGlobal();
        }
        catch (Exception)
        {
            return new GameSettings();   // فایل عمومی خرابه
        }
    }

    private void ShowSettings(GameSettings settings)
    {
        _settings = settings;
        Sections = SettingSections.Build(settings);
    }

    // آمار ممکنه بعد از بازی کردن عوض شده باشه
    public void ShowStats()
    {
        if (_profile is null)
            return;

        var saved = profiles.Load(_profile.Key);
        var time = TimeSpan.FromSeconds(saved.PlayedSeconds);
        PlayTimeText = time.TotalHours >= 1 ? $"{time.TotalHours:0.#} h" : $"{time.Minutes} min";
        LastPlayedText = saved.LastPlayedUtc is { } played
            ? DateTime.SpecifyKind(played, DateTimeKind.Utc).ToLocalTime().ToString("d MMM yyyy")
            : "Never";
        FavoriteText = saved.IsFavorite ? "★" : "☆";
    }

    [RelayCommand]
    private void Save()
    {
        if (_profile is null)
            return;

        // اول تازه بخون، تا زمان بازی پاک نشه
        var latest = profiles.Load(_profile.Key);
        latest.UseGlobal = UseGlobal;
        latest.SettingsJson = GameProfileStore.ToJson(_settings);
        profiles.Save(latest);
        SaveText = "✓ Saved";
    }

    [RelayCommand]
    private void Reset()
    {
        UseGlobal = true;
        ShowSettings(ReadGlobal());
        Save();
    }

    [RelayCommand]
    private async Task PlayAsync()
    {
        if (Game is null)
            return;

        Save();
        await player.PlayAsync(Game.Game);
        ShowStats();
    }

    [RelayCommand]
    private void ToggleFavorite()
    {
        if (_profile is null)
            return;

        var latest = profiles.Load(_profile.Key);
        latest.IsFavorite = !latest.IsFavorite;
        profiles.Save(latest);
        ShowStats();
    }

    // عکس دلخواه خود کاربر
    [RelayCommand]
    private async Task ChangeCoverAsync()
    {
        if (Game is null)
            return;

        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Choose a cover picture",
                FileTypes = FileTypes.Of(".jpg", ".jpeg", ".png"),
            });
            if (file is null)
                return;

            covers.SetCustom(Game.Game.TitleId, file.FullPath);
            Game.CoverImage = covers.Find(Game.Game.TitleId);
            HasCustomCover = true;
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("Could not use this picture", ex.Message);
        }
    }

    // برگشت به کاور اینترنتی
    [RelayCommand]
    private async Task ResetCoverAsync()
    {
        if (Game is null)
            return;

        try
        {
            Game.CoverImage = null;
            covers.RemoveCustom(Game.Game.TitleId);
            HasCustomCover = false;
            Game.CoverImage = await covers.GetAsync(Game.Game.TitleId);
        }
        catch (Exception ex)
        {
            Game.CoverImage = covers.Find(Game.Game.TitleId);
            await Dialogs.AlertAsync("Could not change the cover", ex.Message);
        }
    }

    [RelayCommand]
    private async Task ShowFileAsync()
    {
        if (Path.GetDirectoryName(Game?.Game.FilePath) is { } folder && Directory.Exists(folder))
            await folders.OpenAsync(folder);
        else
            await Dialogs.AlertAsync("Folder not found", "The game's folder is no longer there.");
    }

    // فقط از لیست برمی‌داره؛ فایل بازی پاک نمی‌شه
    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (Game is null)
            return;

        var path = Game.Game.FilePath;
        if (File.Exists(path) && library.IsInFolder(path))
        {
            await Dialogs.AlertAsync("This game is in one of your game folders",
                "It would show up again on the next scan. Move the file, or remove the folder in Settings.");
            return;
        }

        try
        {
            library.Remove(path);
            await Shell.Current.GoToAsync("//LibraryPage");
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("Could not remove the game", ex.Message);
        }
    }

    [RelayCommand]
    private Task BackAsync() => Shell.Current.GoToAsync("..");
}
