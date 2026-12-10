using XemuManager.Core.LibraryManager;
using XemuManager.Core.Xemu;

namespace XemuManager.Desktop;

/// <summary>دکمه Play، هر جای برنامه که باشه: اول چک می‌کنه، بعد اجرا</summary>
public class GamePlayer(GameRunner runner, XemuInstaller installer, XemuConfig config)
{
    // اگه xemu زودتر از این بسته بشه و خطا بده، یعنی بالا نیومده
    private static readonly TimeSpan StartupTime = TimeSpan.FromSeconds(5);

    public async Task PlayAsync(XboxMetaData game)
    {
        try
        {
            if (!await CanStartAsync(game))
                return;

            var exit = runner.Start(game);

            if (await Task.WhenAny(exit, Task.Delay(StartupTime)) == exit && await exit != 0)
                await Dialogs.AlertAsync("xemu closed right after starting",
                    $"Check the files on the System files page. (exit code {await exit})");
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("Could not start the game", ex.Message);
        }
    }

    // هر چیزی که مانع اجراست، با یک پیام واضح
    private async Task<bool> CanStartAsync(XboxMetaData game)
    {
        if (runner.IsRunning)
            return await RefuseAsync("A game is already running", "Close xemu first.");

        if (!File.Exists(game.FilePath))
            return await RefuseAsync("Game not found", $"The file is no longer there:\n{game.FilePath}");

        if (installer.InstalledVersion() is null)
            return await RefuseAsync("xemu is not installed", "Install it from the Emulator page first.");

        // xemu فقط فرمت XISO رو اجرا می‌کنه
        if (game.ImageType != ImageType.Xiso && !await AskAsync("This disc image may not start",
                "It's a Redump image, and xemu only runs the XISO format. You can convert it with the extract-xiso tool."))
            return false;

        var missing = config.MissingSystemFiles();
        return missing.Count == 0 || await AskAsync("System files are missing",
            $"The game can't start without: {string.Join(", ", missing)}.\nAdd them on the System files page.");
    }

    private static async Task<bool> RefuseAsync(string title, string message)
    {
        await Dialogs.AlertAsync(title, message);
        return false;
    }

    private static Task<bool> AskAsync(string title, string message) =>
        Shell.Current.DisplayAlertAsync(title, message, "Start anyway", "Cancel");
}
