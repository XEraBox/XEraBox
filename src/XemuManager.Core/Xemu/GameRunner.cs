using System.Diagnostics;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Xemu;

/// <summary>
/// Starts a game with its settings and counts how long it was played.
/// One game runs at a time, because two xemu instances can't share the hard disk image.
/// </summary>
public class GameRunner(XemuLauncher launcher, XeniaLauncher xenia, XemuConfig config, GameProfileStore profiles)
{
    private Task<int>? _running;

    /// <summary>Raised with the process id as soon as xemu has been started.</summary>
    public event Action<int>? Started;

    public bool IsRunning => _running is { IsCompleted: false };

    /// <returns>A task that completes with xemu's exit code when it closes.</returns>
    public Task<int> Start(XboxMetaData game)
    {
        if (IsRunning)
            throw new InvalidOperationException("A game is already running. Close xemu first.");

        var key = GameProfileStore.KeyOf(game);
        var profile = profiles.Load(key);
        var ownSettings = profile.UseGlobal || game.IsXbox360 ? null : GameProfileStore.SettingsOf(profile);

        var process = game.IsXbox360
            ? xenia.Launch(game, profile.UseGlobal ? null : GameProfileStore.XeniaSettingsOf(profile)?.ToArguments())
            : launcher.Launch(game,
                configPath: config.Prepare(key, ownSettings),
                extraArguments: CommandLine.Split(ownSettings?.ExtraArguments));

        Started?.Invoke(process.Id);

        profile.LastPlayedUtc = DateTime.UtcNow;
        profiles.Save(profile);

        return _running = WaitForExitAsync(process, key);
    }

    private async Task<int> WaitForExitAsync(Process process, string key)
    {
        using (process)
        {
            var clock = Stopwatch.StartNew();
            await process.WaitForExitAsync();

            // Load again: the user may have changed settings while playing
            var profile = profiles.Load(key);
            profile.PlayedSeconds += (long)clock.Elapsed.TotalSeconds;
            profiles.Save(profile);

            return process.ExitCode;
        }
    }
}
