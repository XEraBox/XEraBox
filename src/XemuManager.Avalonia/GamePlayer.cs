using XemuManager.Core.Localization;
using XemuManager.Core.LibraryManager;
using XemuManager.Core.Xemu;
using XemuManager.Ui.Services;

namespace XemuManager.Ui;

/// <summary>دکمه Play، هر جای برنامه که باشه: اول چک می‌کنه، بعد اجرا</summary>
public class GamePlayer(GameRunner runner, XemuInstaller installer, XeniaLauncher xenia, XemuConfig config, ViewModels.CloudSyncViewModel cloud, ViewModels.GameHostViewModel host)
{
    // اگه xemu زودتر از این بسته بشه و خطا بده، یعنی بالا نیومده
    private static readonly TimeSpan StartupTime = TimeSpan.FromSeconds(5);

    public async Task PlayAsync(XboxMetaData game)
    {
        try
        {
            if (!await CanStartAsync(game))
                return;

            // "Play inside XEraBox": the game window is moved into ours as soon as xemu starts
            Action<int>? started = null;
            if (ViewModels.GameHostViewModel.Enabled)
            {
                started = pid => Avalonia.Threading.Dispatcher.UIThread.Post(() => host.Begin(pid, game.Title));
                runner.Started += started;
            }

            Task<int> exit;
            try { exit = runner.Start(game); }
            finally { if (started is not null) runner.Started -= started; }

            _ = exit.ContinueWith(_ => Avalonia.Threading.Dispatcher.UIThread.Post(host.End), TaskScheduler.Default);

            // Play time and favorites changed: send them to the cloud once the game closes
            _ = exit.ContinueWith(_ => cloud.SyncAsync(), TaskScheduler.Default);

            if (await Task.WhenAny(exit, Task.Delay(StartupTime)) == exit && await exit != 0)
                await Dialogs.AlertAsync(Loc.T("Play.ClosedTitle"),
                    Loc.T("Play.ClosedMessage", await exit));
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync(Loc.T("Play.Failed"), ex.Message);
        }
    }

    // هر چیزی که مانع اجراست، با یک پیام واضح
    private async Task<bool> CanStartAsync(XboxMetaData game)
    {
        if (runner.IsRunning)
            return await RefuseAsync(Loc.T("Play.RunningTitle"), Loc.T("Play.RunningMessage"));

        if (!File.Exists(game.FilePath))
            return await RefuseAsync(Loc.T("Play.NotFoundTitle"), Loc.T("Play.NotFoundMessage", game.FilePath));

        // Xbox 360 games: Xenia, with no system files to check
        if (game.IsXbox360)
            return (XeniaPlatform.Supported || await RefuseAsync(Loc.T("Xenia.Unsupported"), Loc.T("Xenia.UnsupportedHint")))
                && (xenia.ExecutablePath() is not null
                || await RefuseAsync(Loc.T("Xenia.NotSetUp"), Loc.T("Xenia.SetUpFirst")));

        if (installer.InstalledVersion() is null)
            return await RefuseAsync(Loc.T("Emulator.NotInstalled"), Loc.T("Play.InstallFirst"));

        // xemu فقط فرمت XISO رو اجرا می‌کنه
        if (game.ImageType != ImageType.Xiso && !await AskAsync(Loc.T("Play.RedumpTitle"),
                Loc.T("Play.RedumpMessage")))
            return false;

        var missing = config.MissingSystemFiles();
        return missing.Count == 0 || await AskAsync(Loc.T("Play.MissingTitle"),
            Loc.T("Play.MissingMessage", string.Join(", ", missing)));
    }

    private static async Task<bool> RefuseAsync(string title, string message)
    {
        await Dialogs.AlertAsync(title, message);
        return false;
    }

    private static Task<bool> AskAsync(string title, string message) =>
        Dialogs.AskAsync(title, message, Loc.T("Play.StartAnyway"), Loc.T("Common.Cancel"));
}
