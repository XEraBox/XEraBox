using System.Diagnostics;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Xemu;

/// <summary>Runs Xbox 360 games with Xenia (Canary). The user points us to the Xenia program, or it sits in our Data/xenia folder.</summary>
public class XeniaLauncher
{
    private static string PathFile => Path.Combine(AppPaths.Data, "xenia-path.txt");

    private static string[] Names => XeniaPlatform.ExecutableNames;

    /// <summary>The Xenia program in a folder (the download can put it one folder down), or null.</summary>
    public static string? Find(string folder)
    {
        if (!Directory.Exists(folder))
            return null;
        foreach (var name in Names)
        {
            var direct = Path.Combine(folder, name);
            if (File.Exists(direct))
                return direct;
        }
        foreach (var name in Names)
            if (Directory.EnumerateFiles(folder, name, SearchOption.AllDirectories).FirstOrDefault() is { } found)
                return found;
        return null;
    }

    /// <returns>The Xenia program, or null if there is none yet.</returns>
    public string? ExecutablePath()
    {
        if (File.Exists(PathFile) && File.ReadAllText(PathFile).Trim() is { Length: > 0 } saved && File.Exists(saved))
            return saved;

        return Find(Path.Combine(AppPaths.Data, "xenia"));
    }

    /// <summary>Remembers where Xenia is. Pass a folder or the exe itself.</summary>
    /// <returns>False if no Xenia program is there.</returns>
    public bool SetPath(string folderOrExe)
    {
        var exe = File.Exists(folderOrExe) ? folderOrExe : Find(folderOrExe);
        if (exe is null)
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(PathFile)!);
        File.WriteAllText(PathFile, exe);
        return true;
    }

    public Process Launch(GameMetaData game, IEnumerable<string>? arguments = null)
    {
        var exe = ExecutablePath() ?? throw new FileNotFoundException("Xenia is not set up.");
        if (!File.Exists(game.FilePath))
            throw new FileNotFoundException("Game file not found.", game.FilePath);

        var startInfo = new ProcessStartInfo
        {
            FileName = exe,
            WorkingDirectory = Path.GetDirectoryName(exe)!,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add(game.FilePath);
        foreach (var argument in arguments ?? [])
            startInfo.ArgumentList.Add(argument);
        return Process.Start(startInfo) ?? throw new InvalidOperationException("Xenia could not be started.");
    }
}
