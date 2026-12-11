using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Platform;

namespace XemuManager.Desktop.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly PathStore _folders;
    private readonly PathStore _files;
    private readonly IFolderPicker _folderPicker;

    [ObservableProperty] public partial List<string> Folders { get; set; } = [];
    [ObservableProperty] public partial List<string> Files { get; set; } = [];
    [ObservableProperty] public partial int ThemeIndex { get; set; }
    [ObservableProperty] public partial bool CheckUpdates { get; set; }

    public SettingsViewModel(LibraryDatabase database, IFolderPicker folderPicker)
    {
        _folderPicker = folderPicker;
        _folders = PathStore.Folders(database);
        _files = PathStore.Files(database);

        // لیست، انتخابی که دفعه قبل ذخیره شده رو نشون بده
        ThemeIndex = Theme.Saved;
        CheckUpdates = UpdateCheck.Enabled;
    }

    public void Load()
    {
        Folders = _folders.Load();
        Files = _files.Load();
    }

    partial void OnThemeIndexChanged(int value)
    {
        if (value >= 0)
            Theme.Apply(Application.Current!, value);
    }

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
            await Dialogs.AlertAsync("Could not add the folder", ex.Message);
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
