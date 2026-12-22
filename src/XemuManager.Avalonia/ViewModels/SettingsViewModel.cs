using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Localization;
using XemuManager.Core.Platform;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly PathStore _folders;
    private readonly PathStore _files;
    private readonly IFolderPicker _folderPicker;
    private readonly ShellViewModel _shell;

    [ObservableProperty] public partial List<string> Folders { get; set; } = [];
    [ObservableProperty] public partial List<string> Files { get; set; } = [];
    [ObservableProperty] public partial int ThemeIndex { get; set; }
    [ObservableProperty] public partial bool CheckUpdates { get; set; }
    [ObservableProperty] public partial int LanguageIndex { get; set; }
    [ObservableProperty] public partial int GlyphIndex { get; set; }
    [ObservableProperty] public partial bool PlayInside { get; set; }
    public bool CanPlayInside => GameHostViewModel.Supported;

    // اسم هر زبان به خط خودش، تا هر کس زبان خودش رو پیدا کنه
    public List<string> LanguageNames { get; } = Loc.Languages.Select(l => l.Name).ToList();

    public List<string> GlyphNames { get; } =
        [Loc.T("Settings.GlyphAuto"), "Xbox", "PlayStation", "Nintendo Switch"];

    public List<string> ThemeNames { get; } =
        [Loc.T("Settings.ThemeDark"), Loc.T("Settings.ThemeLight"), Loc.T("Settings.ThemeSystem")];

    // آپدیت خود برنامه
    public AppUpdateViewModel Updater { get; }

    public CloudSyncViewModel Cloud { get; }

    public SettingsViewModel(LibraryDatabase database, IFolderPicker folderPicker, AppUpdateViewModel updater,
        ShellViewModel shell, CloudSyncViewModel cloud)
    {
        Cloud = cloud;
        _shell = shell;
        Updater = updater;
        _folderPicker = folderPicker;
        _folders = PathStore.Folders(database);
        _files = PathStore.Files(database);

        // لیست، انتخابی که دفعه قبل ذخیره شده رو نشون بده
        ThemeIndex = ThemeService.Saved;
        CheckUpdates = UpdateCheck.Enabled;
        GlyphIndex = _shell.BigPicture.GlyphChoice;
        PlayInside = GameHostViewModel.Enabled;
        LanguageIndex = Loc.Languages.ToList().IndexOf(Loc.Current);
    }

    public void Load()
    {
        Updater.Refresh();
        Folders = _folders.Load();
        Files = _files.Load();
    }

    partial void OnThemeIndexChanged(int value)
    {
        if (value >= 0)
            ThemeService.Apply(value);
    }

    partial void OnLanguageIndexChanged(int value)
    {
        if (value < 0 || Loc.Languages[value] == Loc.Current)
            return;

        // بعد از تموم شدن کار خود لیست انتخاب، صفحه‌ها رو عوض کن
        var code = Loc.Languages[value].Code;
        AppWindow.Post(() => _shell.ChangeLanguage(code));
    }

    partial void OnGlyphIndexChanged(int value)
    {
        if (value < 0)
            return;
        AppSettings.Set("glyphs", value);
        _shell.BigPicture.RefreshGlyphs();
    }

    partial void OnPlayInsideChanged(bool value) => AppSettings.Set(GameHostViewModel.SettingKey, value ? "1" : "0");

    partial void OnCheckUpdatesChanged(bool value) => UpdateCheck.Enabled = value;

    [RelayCommand]
    private async Task AddFolderAsync()
    {
        try
        {
            if (await _folderPicker.PickAsync() is not { } folder)
                return;

            _folders.Add(folder);
            Load();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Settings.FolderFailed"), ex.Message);
        }
    }

    // پارامتر همون مسیرِ سطریه که دکمه‌اش خورده
    [RelayCommand]
    private void RemoveFolder(string folder)
    {
        _folders.Remove(folder);
        Load();
    }

    [RelayCommand]
    private void RemoveFile(string file)
    {
        _files.Remove(file);
        Load();
    }
}
