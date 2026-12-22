using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace XemuManager.Core.Xemu;

/// <summary>
/// What Xenia (Canary) offers on this system. It has builds for Windows (also on ARM, where Windows runs
/// the x64 program) and Linux (x64). There is none for macOS.
/// </summary>
public static class XeniaPlatform
{
    public static bool Supported => OperatingSystem.IsWindows() ||
        (OperatingSystem.IsLinux() && RuntimeInformation.OSArchitecture == Architecture.X64);

    /// <summary>The release file to download.</summary>
    public static Regex Asset { get; } = OperatingSystem.IsWindows()
        ? new(@"windows.*\.zip$", RegexOptions.IgnoreCase)
        : new(@"linux.*\.tar.*\.xz$|linux.*\.tar\.gz$", RegexOptions.IgnoreCase);

    /// <summary>The names the program can have, best first.</summary>
    public static string[] ExecutableNames { get; } = OperatingSystem.IsWindows()
        ? ["xenia_canary.exe", "xenia.exe", "xenia_edge.exe"]
        : ["xenia_canary", "xenia", "xenia_edge"];

    public static string Name => ExecutableNames[0];
}
