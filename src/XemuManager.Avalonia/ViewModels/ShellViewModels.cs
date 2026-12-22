using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using XemuManager.Core.Localization;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

/// <summary>What the window shows: the first-run screens, or the app itself.</summary>
public partial class ShellViewModel(IServiceProvider services) : ObservableObject
{
    [ObservableProperty] public partial object? Current { get; set; }
    [ObservableProperty] public partial FlowDirection Direction { get; set; }

    /// <summary>True while the full-screen, pad-friendly library is shown.</summary>
    [ObservableProperty] public partial bool IsBigPicture { get; set; }

    public GameHostViewModel GameHost => services.GetRequiredService<GameHostViewModel>();

    public BigPictureViewModel BigPicture => services.GetRequiredService<BigPictureViewModel>();

    public async void ToggleBigPicture()
    {
        if (Current is not MainViewModel)
            return;   // not during the first-run screens

        if (!IsBigPicture)
            await services.GetRequiredService<LibraryViewModel>().AppearAsync();
        IsBigPicture = !IsBigPicture;
    }

    public void Start(bool firstRun)
    {
        Direction = AppLanguage.Direction;
        if (firstRun)
        {
            PageMotion.Direction = PageDirection.Fade;
            Current = services.GetRequiredService<WelcomeViewModel>();
        }
        else
            ShowMain();
    }

    public void ShowMain(string page = "Library")
    {
        Direction = AppLanguage.Direction;
        PageMotion.Direction = PageDirection.Fade;

        // The pages read their texts when they are made, so a new language needs new pages
        services.GetRequiredService<Navigator>().Go(page, force: true);
        Current = services.GetRequiredService<MainViewModel>();
    }

    /// <summary>Texts are read when a screen is built, so the welcome screen is built again.</summary>
    public void ReloadWelcome()
    {
        Direction = AppLanguage.Direction;
        var welcome = services.GetRequiredService<WelcomeViewModel>();
        Current = null;
        AppWindow.Post(() => Current = welcome);
    }

    public void ChangeLanguage(string code)
    {
        AppLanguage.Save(code);
        Loc.Use(code);
        ShowMain("Settings");
    }
}

/// <summary>The app after the first-run screens: the menu on the left and one page on the right.</summary>
public partial class MainViewModel(Navigator navigator, AppUpdateViewModel updates, ShellViewModel shell) : ObservableObject
{
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void BigPicture() => shell.ToggleBigPicture();

    public Navigator Nav { get; } = navigator;
    public AppUpdateViewModel Updates { get; } = updates;
}

/// <summary>Knows which page is open and moves between pages.</summary>
public partial class Navigator(IServiceProvider services) : ObservableObject
{
    private static readonly string[] Order = ["Library", "Emulator", "Setup", "Settings"];

    [ObservableProperty] public partial object? Content { get; set; }

    /// <summary>The menu item that is lit: Library, Emulator, Setup or Settings</summary>
    [ObservableProperty] public partial string Active { get; set; } = "Library";

    public void Go(string page, bool force = false)
    {
        if (!force && page == Active && Content is not GameDetailViewModel)
            return;

        var from = Array.IndexOf(Order, Active);
        var to = Array.IndexOf(Order, page);
        PageMotion.Direction = Content is GameDetailViewModel ? PageDirection.Back
            : to > from ? PageDirection.Down
            : to < from ? PageDirection.Up
            : PageDirection.Fade;

        Active = page;
        Content = page switch
        {
            "Emulator" => services.GetRequiredService<EmulatorViewModel>(),
            "Setup" => services.GetRequiredService<SetupViewModel>(),
            "Settings" => services.GetRequiredService<SettingsViewModel>(),
            _ => services.GetRequiredService<LibraryViewModel>(),
        };
    }

    public void OpenDetails(GameCard game)
    {
        var detail = services.GetRequiredService<GameDetailViewModel>();
        detail.Load(game);
        PageMotion.Direction = PageDirection.Forward;
        Content = detail;
    }

    public void Back() => Go("Library");
}
