using System.Diagnostics;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Xemu;

/// <summary>Runs Xbox 360 games with Xenia (Canary). The user points us to xenia_canary.exe, or it sits in our Data\xenia folder.</summary>
public class XeniaLauncher
{
    private static string PathFile => Path.Combine(AppPaths.Data, "xenia-path.txt");

    private static readonly string[] Names = ["xenia_canary.exe", "xenia.exe", "xenia_edge.exe"];

    /// <returns>The Xenia program, or null if there is none yet.</returns>
    public string? ExecutablePath()
    {
        if (File.Exists(PathFile) && File.ReadAllText(PathFile).Trim() is { Length: > 0 } saved && File.Exists(saved))
            return saved;

        var own = Path.Combine(AppPaths.Data, "xenia");
        return Names.Select(name => Path.Combine(own, name)).FirstOrDefault(File.Exists);
    }

    /// <summary>Remembers where Xenia is. Pass a folder or the exe itself.</summary>
    /// <returns>False if no Xenia program is there.</returns>
    public bool SetPath(string folderOrExe)
    {
        var exe = File.Exists(folderOrExe)
            ? folderOrExe
            : Names.Select(name => Path.Combine(folderOrExe, name)).FirstOrDefault(File.Exists);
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
