using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.DownloadManager.Exceptions;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;

namespace XemuManager.Desktop.ViewModels;

// XemuInstaller رو خود MAUI می‌سازه و می‌فرسته (Dependency Injection)
public partial class EmulatorViewModel(XemuInstaller installer, IFolderOpener folders) : ObservableObject
{
    private string? _latest;

    public string InstallDirectory => installer.InstallDirectory;

    [ObservableProperty] public partial string VersionText { get; set; } = "";
    [ObservableProperty] public partial string LatestText { get; set; } = "";
    [ObservableProperty] public partial string InstallText { get; set; } = "Install xemu";
    [ObservableProperty] public partial bool IsInstalled { get; set; }
    [ObservableProperty] public partial bool IsDownloading { get; set; }
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial string ProgressText { get; set; } = "";

    public async Task LoadAsync()
    {
        if (IsDownloading)
            return;

        ShowStatus();

        // نسخه جدید رو از GitHub بپرس
        if (_latest is not null)
            return;

        LatestText = "Checking for the latest version…";
        try
        {
            _latest = await installer.LatestVersionAsync();
            ShowStatus();
        }
        catch (Exception ex)
        {
            LatestText = $"Couldn't check for updates: {Explain(ex)}";
        }
    }

    private void ShowStatus()
    {
        var installed = installer.InstalledVersion();

        IsInstalled = installed is not null;
        VersionText = installed is null ? "xemu is not installed" : $"xemu {installed}";
        InstallText = installed is null ? "Install xemu"
            : _latest is not null && _latest != installed ? "Update"
            : "Reinstall";

        if (_latest is not null)
            LatestText = _latest == installed ? "You have the latest version." : $"Latest version: {_latest}";
    }

    // دکمه Cancel همون توکنی که InstallAsync گرفته رو لغو می‌کنه
    [RelayCommand]
    private void CancelInstall() => InstallCommand.Cancel();

    [RelayCommand]
    private async Task InstallAsync(CancellationToken cancellationToken)
    {
        IsDownloading = true;
        Progress = 0;
        ProgressText = "Connecting to GitHub…";

        try
        {
            await installer.InstallAsync(cancellationToken, new Progress<DownloadProgress>(ShowProgress));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // کاربر خودش Cancel زد
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("xemu was not installed", Explain(ex));
        }
        finally
        {
            IsDownloading = false;
            ShowStatus();
        }
    }

    private void ShowProgress(DownloadProgress p)
    {
        const double MB = 1_048_576;
        if (p.Total is { } total && total > 0)
        {
            Progress = (double)p.Received / total;
            ProgressText = p.Received == total
                ? "Unpacking…"
                : $"Downloading {p.Received / MB:0.0} of {total / MB:0.0} MB";
        }
        else
        {
            ProgressText = $"Downloading {p.Received / MB:0.0} MB";
        }
    }

    [RelayCommand]
    private Task OpenFolderAsync() => folders.OpenAsync(InstallDirectory);

    // خطا رو به زبون آدمیزاد
    private static string Explain(Exception ex) => ex switch
    {
        DownloadException { Error: DownloadError.NoConnection or DownloadError.ServerUnreachable } =>
            "GitHub can't be reached. Check your internet connection.",
        DownloadException { Error: DownloadError.RateLimited or DownloadError.AccessDenied } =>
            "GitHub is limiting requests right now. Try again later.",
        DownloadException { Error: DownloadError.IncompleteFile } =>
            "The download stopped before it finished. Try again.",
        IOException => $"A file couldn't be written. Close xemu if it's running. ({ex.Message})",
        _ => ex.Message,
    };
}
