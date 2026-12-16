using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Localization;
using XemuManager.Core.Platform;
using XemuManager.Desktop.Views;

namespace XemuManager.Desktop.ViewModels;

/// <summary>
/// صفحه راه‌اندازی بار اول. دیتابیس و تنظیمات xemu رو اول کار نمی‌گیره:
/// تا کاربر محل داده‌ها رو انتخاب نکرده نباید ساخته بشن.
/// </summary>
public partial class WelcomeViewModel(IServiceProvider services, IFolderPicker folderPicker) : ObservableObject
{
    private const int Steps = 4;
    private int _theme;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLanguageStep), nameof(IsStorageStep), nameof(IsEmulatorStep),
        nameof(IsFilesStep), nameof(CanGoBack), nameof(NextText), nameof(StepText))]
    public partial int Step { get; set; } = 1;

    public bool IsLanguageStep => Step == 1;
    public bool IsStorageStep => Step == 2;
    public bool IsEmulatorStep => Step == 3;
    public bool IsFilesStep => Step == 4;

    // بعد از انتخاب محل داده‌ها دیگه نمی‌شه برگشت سراغش
    public bool CanGoBack => Step is 2 or 4;

    public string StepText => Loc.T("Welcome.Step", Step, Steps);
    public string NextText => Loc.T(Step == Steps ? "Welcome.Finish" : "Welcome.Next");

    // ---- ۱. زبان و تم
    public List<string> LanguageNames => Loc.Languages.Select(l => l.Name).ToList();

    public List<string> ThemeNames =>
        [Loc.T("Settings.ThemeDark"), Loc.T("Settings.ThemeLight"), Loc.T("Settings.ThemeSystem")];

    public int LanguageIndex
    {
        get => Loc.Languages.ToList().IndexOf(Loc.Current);
        set
        {
            if (value < 0 || Loc.Languages[value] == Loc.Current)
                return;

            Loc.Use(Loc.Languages[value].Code);
            // متن‌ها موقع ساخته شدن صفحه خونده می‌شن، پس صفحه رو از نو می‌سازیم
            Application.Current!.Dispatcher.Dispatch(() =>
                Application.Current.Windows[0].Page = services.GetRequiredService<WelcomePage>());
        }
    }

    public int ThemeIndex
    {
        get => _theme;
        set
        {
            if (value < 0)
                return;
            _theme = value;
            Theme.Apply(Application.Current!, value, save: false);
        }
    }

    // ---- ۲. محل داده‌ها
    public bool CanBePortable => AppPaths.CanBePortable;

    [ObservableProperty] public partial bool Portable { get; set; } = AppPaths.CanBePortable;

    public bool Normal => !Portable;

    partial void OnPortableChanged(bool value) => OnPropertyChanged(nameof(Normal));

    [RelayCommand]
    private void ChoosePortable() => Portable = CanBePortable;

    [RelayCommand]
    private void ChooseNormal() => Portable = false;

    // ---- ۳. پوشه امولاتور
    [ObservableProperty] public partial string XemuPath { get; set; } = "";
    [ObservableProperty] public partial bool ShowUsbWarning { get; set; }

    private XemuLocation Location => services.GetRequiredService<XemuLocation>();

    private void ShowLocation()
    {
        XemuPath = Location.Current;
        ShowUsbWarning = Location.LeftBehindOnUsb;
    }

    [RelayCommand]
    private async Task ChangeXemuFolderAsync()
    {
        try
        {
            if (await folderPicker.PickAsync() is not { } folder)
                return;

            await Location.ChangeAsync(folder);
            ShowLocation();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Emulator.FolderFailed"), ex.Message);
        }
    }

    // ---- ۴. فایل‌های سیستمی و بازی‌ها
    [ObservableProperty] public partial SetupViewModel? SystemFiles { get; set; }
    [ObservableProperty] public partial string GameFolders { get; set; } = "";

    private void ShowFiles()
    {
        SystemFiles = services.GetRequiredService<SetupViewModel>();
        SystemFiles.Load();
        ShowFolders();
    }

    private void ShowFolders() => GameFolders =
        string.Join("\n", PathStore.Folders(services.GetRequiredService<LibraryDatabase>()).Load());

    [RelayCommand]
    private async Task AddGameFolderAsync()
    {
        try
        {
            if (await folderPicker.PickAsync() is not { } folder)
                return;

            PathStore.Folders(services.GetRequiredService<LibraryDatabase>()).Add(folder);
            ShowFolders();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Settings.FolderFailed"), ex.Message);
        }
    }

    // ---- دکمه‌ها
    [RelayCommand]
    private void Back() => Step--;

    [RelayCommand]
    private async Task NextAsync()
    {
        try
        {
            switch (Step)
            {
                case 2:
                    // از اینجا به بعد می‌شه چیزی ذخیره کرد
                    AppPaths.Choose(Portable);
                    AppLanguage.Save(Loc.Current.Code);
                    Theme.Apply(Application.Current!, ThemeIndex);
                    ShowLocation();
                    break;
                case 3:
                    ShowFiles();
                    break;
                case Steps:
                    Application.Current!.Windows[0].Page = new AppShell();
                    return;
            }

            Step++;
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Welcome.Failed"), ex.Message);
        }
    }
}
