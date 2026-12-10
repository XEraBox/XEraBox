using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Xemu;

namespace XemuManager.Desktop.ViewModels;

public partial class SetupViewModel(LibraryDatabase database) : ObservableObject
{
    public List<SystemFileItem> Items { get; } =
    [
        new(SystemFile.BootRom, "MCPX boot ROM",
            "The small startup file that runs first. 512 bytes.", [".bin", ".rom"]),
        new(SystemFile.Bios, "Flash BIOS",
            "The system software the console starts from. 256 KB to 1 MB.", [".bin", ".rom"]),
        new(SystemFile.HardDisk, "Hard disk image",
            "Stands in for the console's hard drive (.qcow2). Saves live here.", [".qcow2", ".img"]),
    ];

    [ObservableProperty] public partial string Summary { get; set; } = "";

    public void Load()
    {
        foreach (var item in Items)
        {
            var path = new PathStore(database, item.Kind).Load().FirstOrDefault();
            item.PathText = path ?? "No file chosen";
            item.IsReady = path is not null && SystemFile.Check(item.Kind, path) is null;
        }

        var ready = Items.Count(item => item.IsReady);
        Summary = ready == Items.Count
            ? "All set. xemu has everything it needs."
            : $"xemu needs three files to start a game. {ready} of {Items.Count} added.";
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
                await Dialogs.AlertAsync("That doesn't look right", problem);
                return;
            }

            new PathStore(database, item.Kind).Set(file.FullPath);
            Load();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("Could not add the file", ex.Message);
        }
    }
}
