using XemuManager.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.Data;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

// IQueryAttributable یعنی: وقتی میایم این صفحه، می‌تونیم بهش اطلاعات بفرستیم
public partial class GameDetailViewModel(
    GameProfileStore profiles, XemuConfig config, GameLibrary library, GamePlayer player, IFolderOpener folders,
    CoverStore covers, IControllerList controllers, Navigator navigator, IFilePicker picker)
    : ObservableObject
{
    private GameProfile? _profile;
    private GameSettings _settings = new();
    private XeniaGameSettings _xeniaSettings = new();

    [ObservableProperty] public partial GameCard? Game { get; set; }
    [ObservableProperty] public partial List<SettingSection> Sections { get; set; } = [];
    [ObservableProperty] public partial string PlayTimeText { get; set; } = "";
    [ObservableProperty] public partial string LastPlayedText { get; set; } = "";
    [ObservableProperty] public partial string FavoriteText { get; set; } = "☆";
    [ObservableProperty] public partial string SaveText { get; set; } = Loc.T("Detail.Save");
    [ObservableProperty] public partial bool HasCustomCover { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsesOwnSettings))]
    public partial bool UseGlobal { get; set; } = true;

    // وقتی تنظیمات عمومی روشنه، بقیه کادرها غیرفعالن
    public bool UsesOwnSettings => !UseGlobal;

    public void Load(GameCard game)
    {
        Game = game;
        _profile = profiles.Load(GameProfileStore.KeyOf(game.Game));
        UseGlobal = _profile.UseGlobal;
        SaveText = Loc.T("Detail.Save");
        HasCustomCover = covers.HasCustom(game.Game.TitleId);
        if (game.Game.IsXbox360)
            ShowXeniaSettings(GameProfileStore.XeniaSettingsOf(_profile) ?? new XeniaGameSettings());
        else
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
        Sections = SettingSections.Build(settings, controllers.Connected());
    }

    private void ShowXeniaSettings(XeniaGameSettings settings)
    {
        _xeniaSettings = settings;
        Sections = SettingSections.BuildXenia(settings);
    }

    // آمار ممکنه بعد از بازی کردن عوض شده باشه
    public void ShowStats()
    {
        if (_profile is null)
            return;

        var saved = profiles.Load(_profile.Key);
        var time = TimeSpan.FromSeconds(saved.PlayedSeconds);
        PlayTimeText = time.TotalHours >= 1 ? Loc.T("Detail.Hours", time.TotalHours) : Loc.T("Detail.Minutes", time.Minutes);
        LastPlayedText = saved.LastPlayedUtc is { } played
            ? DateTime.SpecifyKind(played, DateTimeKind.Utc).ToLocalTime().ToString("d MMM yyyy")
            : Loc.T("Detail.Never");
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
        latest.SettingsJson = Game?.Game.IsXbox360 == true
            ? GameProfileStore.ToJson(_xeniaSettings)
            : GameProfileStore.ToJson(_settings);
        profiles.Save(latest);
        SaveText = Loc.T("Detail.Saved");
    }

    [RelayCommand]
    private void Reset()
    {
        UseGlobal = true;
        if (Game?.Game.IsXbox360 == true)
            ShowXeniaSettings(new XeniaGameSettings());
        else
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
            var file = (await picker.PickFilesAsync(Loc.T("Detail.PickCover"), false, ".jpg", ".jpeg", ".png"))
                .FirstOrDefault();
            if (file is null)
                return;

            covers.SetCustom(Game.Game.TitleId, file);
            Game.CoverImage = covers.Find(Game.Game.TitleId);
            HasCustomCover = true;
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Detail.CoverFailed"), ex.Message);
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
            await Dialogs.AlertAsync(Loc.T("Detail.CoverResetFailed"), ex.Message);
        }
    }

    [RelayCommand]
    private async Task ShowFileAsync()
    {
        if (Path.GetDirectoryName(Game?.Game.FilePath) is { } folder && Directory.Exists(folder))
            await folders.OpenAsync(folder);
        else
            await Dialogs.AlertAsync(Loc.T("Detail.NoFolderTitle"), Loc.T("Detail.NoFolderMessage"));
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
            await Dialogs.AlertAsync(Loc.T("Detail.InFolderTitle"),
                Loc.T("Detail.InFolderMessage"));
            return;
        }

        try
        {
            library.Remove(path);
            navigator.Back();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Library.RemoveFailed"), ex.Message);
        }
    }

    [RelayCommand]
    private void Back() => navigator.Back();
}
