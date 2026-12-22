using XemuManager.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.DownloadManager.Exceptions;
using XemuManager.Core.DownloadManager.FileDownloader;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

// XemuInstaller رو خود MAUI می‌سازه و می‌فرسته (Dependency Injection)
public partial class EmulatorViewModel(XemuInstaller installer, IFolderOpener folders,
    XemuLocation location, IFolderPicker folderPicker, GameRunner runner, XeniaLauncher xenia, XeniaInstaller xeniaInstaller) : ObservableObject
{
    private string? _latest;

    public string InstallDirectory => installer.InstallDirectory;

    [ObservableProperty] public partial string XeniaText { get; set; } = xenia.ExecutablePath() ?? Loc.T("Xenia.NotSetUp");

    [ObservableProperty] public partial bool XeniaBusy { get; set; }
    public bool XeniaSupported => XemuManager.Core.Xemu.XeniaPlatform.Supported;
    [ObservableProperty] public partial string XeniaStatus { get; set; } = "";

    /// <summary>Downloads Xenia Canary from its official releases and uses it.</summary>
    [RelayCommand]
    private async Task InstallXeniaAsync()
    {
        XeniaBusy = true;
        XeniaStatus = Loc.T("Xenia.Downloading");
        try
        {
            await xeniaInstaller.InstallAsync(progress: new Progress<DownloadProgress>(p =>
                XeniaStatus = p.Total is { } total && total > 0
                    ? Loc.T("Emulator.DownloadingOf", p.Received / 1_048_576.0, total / 1_048_576.0)
                    : Loc.T("Emulator.Downloading", p.Received / 1_048_576.0)));
            XeniaText = xenia.ExecutablePath() ?? "";
            XeniaStatus = Loc.T("Xenia.Installed", xeniaInstaller.InstalledVersion() ?? "");
        }
        catch (Exception ex)
        {
            XeniaStatus = "";
            await Dialogs.AlertAsync(Loc.T("Emulator.InstallFailed"), Explain(ex));
        }
        finally
        {
            XeniaBusy = false;
        }
    }

    [RelayCommand]
    private async Task ChooseXeniaAsync()
    {
        try
        {
            if (await folderPicker.PickAsync() is not { } folder)
                return;
            if (!xenia.SetPath(folder))
            {
                await Dialogs.AlertAsync(Loc.T("Xenia.NotFound"), Loc.T("Xenia.NotFoundMessage"));
                return;
            }
            XeniaText = xenia.ExecutablePath() ?? "";
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Emulator.FolderFailed"), ex.Message);
        }
    }

    [ObservableProperty] public partial string VersionText { get; set; } = "";
    [ObservableProperty] public partial string LatestText { get; set; } = "";
    [ObservableProperty] public partial string InstallText { get; set; } = "";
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

        LatestText = Loc.T("Emulator.Checking");
        try
        {
            _latest = await installer.LatestVersionAsync();
            ShowStatus();
        }
        catch (Exception ex)
        {
            LatestText = Loc.T("Emulator.CheckFailed", Explain(ex));
        }
    }

    private void ShowStatus()
    {
        var installed = installer.InstalledVersion();

        IsInstalled = installed is not null;
        VersionText = installed is null ? Loc.T("Emulator.NotInstalled") : $"xemu {installed}";
        InstallText = installed is null ? Loc.T("Emulator.Install")
            : _latest is not null && _latest != installed ? Loc.T("Emulator.Update")
            : Loc.T("Emulator.Reinstall");

        if (_latest is not null)
            LatestText = _latest == installed ? Loc.T("Emulator.UpToDate") : Loc.T("Emulator.Latest", _latest);
    }

    // دکمه Cancel همون توکنی که InstallAsync گرفته رو لغو می‌کنه
    [RelayCommand]
    private void CancelInstall() => InstallCommand.Cancel();

    [RelayCommand]
    private async Task InstallAsync(CancellationToken cancellationToken)
    {
        IsDownloading = true;
        Progress = 0;
        ProgressText = Loc.T("Emulator.Connecting");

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
            await Dialogs.AlertAsync(Loc.T("Emulator.InstallFailed"), Explain(ex));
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
                ? Loc.T("Emulator.Unpacking")
                : Loc.T("Emulator.DownloadingOf", p.Received / MB, total / MB);
        }
        else
        {
            ProgressText = Loc.T("Emulator.Downloading", p.Received / MB);
        }
    }

    [RelayCommand]
    private async Task ChangeFolderAsync()
    {
        // وسط دانلود یا بازی، پوشه رو عوض نمی‌کنیم
        if (IsDownloading || runner.IsRunning)
        {
            await Dialogs.AlertAsync(Loc.T("Emulator.FolderFailed"), Loc.T("Emulator.Busy"));
            return;
        }

        try
        {
            if (await folderPicker.PickAsync() is not { } folder)
                return;

            var copied = await location.ChangeAsync(folder);
            OnPropertyChanged(nameof(InstallDirectory));
            ShowStatus();

            if (copied)
                await Dialogs.AlertAsync(Loc.T("Emulator.ChangeFolder"), Loc.T("Emulator.FolderCopied"));
            if (location.LeftBehindOnUsb)
                await Dialogs.AlertAsync(Loc.T("Emulator.ChangeFolder"), Loc.T("Emulator.Outside"));
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Emulator.FolderFailed"), ex.Message);
        }
    }

    [RelayCommand]
    private Task OpenFolderAsync() => folders.OpenAsync(InstallDirectory);

    // خطا رو به زبون آدمیزاد
    private static string Explain(Exception ex) => ex switch
    {
        DownloadException { Error: DownloadError.NoConnection or DownloadError.ServerUnreachable } =>
            Loc.T("Emulator.NoConnection"),
        DownloadException { Error: DownloadError.RateLimited or DownloadError.AccessDenied } =>
            Loc.T("Emulator.RateLimited"),
        DownloadException { Error: DownloadError.IncompleteFile } =>
            Loc.T("Emulator.Incomplete"),
        IOException => Loc.T("Emulator.WriteFailed", ex.Message),
        _ => ex.Message,
    };
}
