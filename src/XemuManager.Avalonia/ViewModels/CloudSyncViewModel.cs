using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Localization;
using XemuManager.Core.Sync;
using XemuManager.Ui.Platform;
using XemuManager.Ui.Services;

namespace XemuManager.Ui.ViewModels;

/// <summary>One cloud service in the list: Google Drive or Dropbox.</summary>
public partial class CloudProvider(ICloudAccount account, string id) : ObservableObject
{
    public ICloudAccount Account { get; } = account;
    public string Id { get; } = id;
    public string Name => Account.Name;

    [ObservableProperty] public partial bool IsSignedIn { get; set; } = account.IsSignedIn;
    public bool IsAvailable => Account.IsAvailable;
    public bool CanSignIn => IsAvailable && !IsSignedIn;
    public string State => !IsAvailable ? Loc.T("Cloud.NotSetUp") : IsSignedIn ? Loc.T("Cloud.SignedIn") : "";

    partial void OnIsSignedInChanged(bool value)
    {
        OnPropertyChanged(nameof(CanSignIn));
        OnPropertyChanged(nameof(State));
    }
}

/// <summary>
/// Cloud sync of the profile. One service is in use at a time: signing in to one signs out of the other.
/// It syncs when the app starts (if signed in), when asked, and after a game closes.
/// </summary>
public partial class CloudSyncViewModel : ObservableObject
{
    // Which service this computer uses. Kept apart from preferences.json, which travels to the cloud
    private static string ChoicePath => Path.Combine(AppPaths.Data, "sync", "provider.txt");

    private readonly ProfileData _data;
    private readonly SemaphoreSlim _one = new(1, 1);
    private ProfileSync? _sync;

    public List<CloudProvider> Providers { get; }

    [ObservableProperty] public partial string StatusText { get; set; } = Loc.T("Cloud.Off");
    [ObservableProperty] public partial bool IsBusy { get; set; }
    [ObservableProperty] public partial bool HasConflict { get; set; }
    public bool IsOn => Active is not null;
    public bool CanSync => IsOn && !IsBusy;
    public bool IsIdle => !IsBusy;

    public CloudProvider? Active => Providers.FirstOrDefault(p => p.IsSignedIn && p.Id == (File.Exists(ChoicePath) ? File.ReadAllText(ChoicePath) : null));

    public CloudSyncViewModel(LibraryDatabase database)
    {
        _data = new ProfileData(AppPaths.Data, database);
        Providers =
        [
            new CloudProvider(new GoogleAccount(), "google"),
            new CloudProvider(new DropboxAccount(), "dropbox"),
        ];
        StatusText = IsOn ? Loc.T("Cloud.SignedIn") + ": " + Active!.Name : Loc.T("Cloud.Off");
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanSync));
        OnPropertyChanged(nameof(IsIdle));
    }

    [RelayCommand]
    private async Task SignInAsync(CloudProvider provider)
    {
        try
        {
            IsBusy = true;
            StatusText = Loc.T("Cloud.Syncing");
            await provider.Account.SignInAsync();

            // Only one service at a time
            foreach (var other in Providers.Where(p => p != provider && p.IsSignedIn))
            {
                other.Account.SignOut();
                other.IsSignedIn = false;
            }
            provider.IsSignedIn = true;
            Directory.CreateDirectory(Path.GetDirectoryName(ChoicePath)!);
            File.WriteAllText(ChoicePath, provider.Id);
            _sync = null;
            OnPropertyChanged(nameof(IsOn));
        }
        catch (Exception ex)
        {
            StatusText = Loc.T("Cloud.Failed", ex.Message);
            return;
        }
        finally
        {
            IsBusy = false;
        }
        await SyncAsync();
    }

    [RelayCommand]
    private void SignOut(CloudProvider provider)
    {
        provider.Account.SignOut();
        provider.IsSignedIn = false;
        _sync?.Forget();
        _sync = null;
        HasConflict = false;
        StatusText = Loc.T("Cloud.Off");
        OnPropertyChanged(nameof(IsOn));
        OnPropertyChanged(nameof(CanSync));
    }

    /// <summary>Safe to call from any thread, and often: calls wait for each other.</summary>
    [RelayCommand]
    public async Task SyncAsync()
    {
        if (Active is not { } provider)
            return;

        await _one.WaitAsync();
        try
        {
            AppWindow.Post(() => { IsBusy = true; StatusText = Loc.T("Cloud.Syncing"); });
            _sync ??= new ProfileSync(_data, provider.Account.Store, Environment.MachineName);
            var result = await Task.Run(() => _sync.SyncAsync());
            Show(result);
        }
        catch (Exception ex)
        {
            AppWindow.Post(() => StatusText = Loc.T("Cloud.Failed", ex.Message));
        }
        finally
        {
            AppWindow.Post(() => IsBusy = false);
            _one.Release();
        }
    }

    [RelayCommand]
    private Task KeepThisAsync() => ResolveAsync(true);

    [RelayCommand]
    private Task KeepCloudAsync() => ResolveAsync(false);

    private async Task ResolveAsync(bool keepThisDevice)
    {
        if (_sync is null)
            return;
        await _one.WaitAsync();
        try
        {
            IsBusy = true;
            Show(await Task.Run(() => _sync.ResolveAsync(keepThisDevice)));
        }
        catch (Exception ex)
        {
            StatusText = Loc.T("Cloud.Failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
            _one.Release();
        }
    }

    private void Show(SyncResult result) => AppWindow.Post(() =>
    {
        HasConflict = result.Outcome == SyncOutcome.Conflict;
        StatusText = result.Outcome switch
        {
            SyncOutcome.Conflict => Loc.T("Cloud.Conflict"),
            SyncOutcome.Uploaded => Loc.T("Cloud.Uploaded"),
            SyncOutcome.Downloaded => Loc.T("Cloud.Downloaded"),
            SyncOutcome.UpToDate => Loc.T("Cloud.UpToDate"),
            _ => Loc.T("Cloud.UpToDate"),
        };
        if (result.Outcome == SyncOutcome.Downloaded)
            _ = _library?.AppearAsync();
    });

    private LibraryViewModel? _library;

    /// <summary>The library shows favorites and covers, so it reloads after a download.</summary>
    public void Attach(LibraryViewModel library) => _library = library;
}
