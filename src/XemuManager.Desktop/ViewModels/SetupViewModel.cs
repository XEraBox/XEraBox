using XemuManager.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Xemu;

namespace XemuManager.Desktop.ViewModels;

public partial class SetupViewModel(LibraryDatabase database) : ObservableObject
{
    public List<SystemFileItem> Items { get; } =
    [
        new(SystemFile.BootRom, Loc.T("Setup.BootRom"), Loc.T("Setup.BootRomHint"), [".bin", ".rom"]),
        new(SystemFile.Bios, Loc.T("Setup.Bios"), Loc.T("Setup.BiosHint"), [".bin", ".rom"]),
        new(SystemFile.HardDisk, Loc.T("Setup.HardDisk"), Loc.T("Setup.HardDiskHint"), [".qcow2", ".img"]),
    ];

    [ObservableProperty] public partial string Summary { get; set; } = "";

    public void Load()
    {
        foreach (var item in Items)
        {
            var path = new PathStore(database, item.Kind).First();
            item.PathText = path ?? Loc.T("Setup.NoFile");
            item.IsReady = path is not null && SystemFile.Check(item.Kind, path) is null;
        }

        var ready = Items.Count(item => item.IsReady);
        Summary = ready == Items.Count
            ? Loc.T("Setup.AllSet")
            : Loc.T("Setup.Progress", ready, Items.Count);
    }

    [RelayCommand]
    private async Task ChooseAsync(SystemFileItem item)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                FileTypes = FileTypes.Of(item.Extensions),
            });
            if (file is null)
                return;

            // قبل از ذخیره، چک کن فایل درسته
            if (SystemFile.Check(item.Kind, file.FullPath) is { } problem)
            {
                await Dialogs.AlertAsync(Loc.T("Setup.WrongTitle"), problem);
                return;
            }

            new PathStore(database, item.Kind).Set(file.FullPath);
            Load();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Setup.AddFailed"), ex.Message);
        }
    }
}
