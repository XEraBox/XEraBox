using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core;
using XemuManager.Core.DownloadManager.Exceptions;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.Localization;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

/// <summary>آپدیت خود XEraBox. یکی برای کل برنامه، تا دانلود با عوض شدن صفحه گم نشه</summary>
public partial class AppUpdateViewModel(AppUpdater updater, IAppInstaller installer, GameRunner runner)
    : ObservableObject
{
    private AppRelease? _release;

    // از خود فایل برنامه؛ AppInfo توی نسخه بدون پکیج عدد درستی نمی‌ده
    private static readonly string CurrentVersion =
        typeof(AppUpdateViewModel).Assembly.GetName().Version!.ToString(3);

    public string VersionText => Loc.T("Update.Version", CurrentVersion);

    [ObservableProperty] public partial string StatusText { get; set; } = "";
    [ObservableProperty] public partial bool HasUpdate { get; set; }

    // زبان ممکنه عوض شده باشه
    public void Refresh() => OnPropertyChanged(nameof(VersionText));

    // موقع باز شدن برنامه: فقط برچسب کنار Settings روشن می‌شه، پنجره‌ای نمیاد
    public async Task CheckQuietlyAsync()
    {
        try
        {
            await FindAsync();
        }
        catch (Exception ex)
        {
            // بدون اینترنت مزاحم کاربر نمی‌شیم
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private async Task<AppRelease?> FindAsync()
    {
        _release = await updater.CheckAsync(CurrentVersion);
        HasUpdate = _release is not null;
        StatusText = _release is null ? Loc.T("Emulator.UpToDate") : Loc.T("Update.AppTitle", _release.Version);
        return _release;
    }

    [RelayCommand]
    private async Task CheckAsync()
    {
        StatusText = Loc.T("Emulator.Checking");
        try
        {
            await FindAsync();
        }
        catch (Exception ex)
        {
            StatusText = Loc.T("Emulator.CheckFailed", Explain(ex));
        }
    }

    [RelayCommand]
    private async Task UpdateAsync()
    {
        if (_release is null)
            return;

        // بستن برنامه وسط بازی، زمان بازی رو گم می‌کنه
        if (runner.IsRunning)
        {
            await Dialogs.AlertAsync(Loc.T("Play.RunningTitle"), Loc.T("Play.RunningMessage"));
            return;
        }

        try
        {
            StatusText = Loc.T("Emulator.Connecting");
            var progress = new Progress<DownloadProgress>(p =>
            {
                const double MB = 1_048_576;
                StatusText = p.Total is { } total && total > 0
                    ? Loc.T("Emulator.DownloadingOf", p.Received / MB, total / MB)
                    : Loc.T("Emulator.Downloading", p.Received / MB);
            });

            var file = await updater.DownloadAsync(_release, progress: progress);
            installer.Start(file);
            AppWindow.Quit();
        }
        catch (Exception ex)
        {
            StatusText = Loc.T("Update.Failed", Explain(ex));
        }
    }

    private static string Explain(Exception ex) => ex switch
    {
        DownloadException { Error: DownloadError.NoConnection or DownloadError.ServerUnreachable } =>
            Loc.T("Emulator.NoConnection"),
        DownloadException { Error: DownloadError.RateLimited or DownloadError.AccessDenied } =>
            Loc.T("Emulator.RateLimited"),
        DownloadException { Error: DownloadError.IncompleteFile } =>
            Loc.T("Emulator.Incomplete"),
        _ => ex.Message,
    };
}
