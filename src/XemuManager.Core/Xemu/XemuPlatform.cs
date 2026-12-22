using System.Runtime.InteropServices;

namespace XemuManager.Core.Xemu;

/// <summary>
/// Everything about xemu that differs between platforms, keyed by .NET runtime identifier.
/// </summary>
/// <param name="AssetPattern">Regex for the release asset to download.</param>
/// <param name="Executable">Path of the program to run, relative to the install directory.</param>
public record XemuPlatform(string AssetPattern, string Executable)
{
    private const string MacAsset = @"^xemu-[0-9.]+-macos-universal\.zip$";
    private const string MacExecutable = "xemu.app/Contents/MacOS/xemu";

    private static readonly Dictionary<string, XemuPlatform> Platforms = new()
    {
        ["win-x64"] = new(@"^xemu-[0-9.]+-windows-x86_64\.zip$", "xemu.exe"),
        ["win-arm64"] = new(@"^xemu-[0-9.]+-windows-arm64\.zip$", "xemu.exe"),
        ["linux-x64"] = new(@"^xemu-[0-9.]+-x86_64\.AppImage$", "xemu.AppImage"),
        ["linux-arm64"] = new(@"^xemu-[0-9.]+-aarch64\.AppImage$", "xemu.AppImage"),
        ["osx-x64"] = new(MacAsset, MacExecutable),
        ["osx-arm64"] = new(MacAsset, MacExecutable),
        ["maccatalyst-x64"] = new(MacAsset, MacExecutable),
        ["maccatalyst-arm64"] = new(MacAsset, MacExecutable),
    };

    /// <summary>"win-x64", "osx-arm64", "linux-arm64" ...: the system and CPU this runs on.</summary>
    public static string CurrentId
    {
        get
        {
            var system = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux";
            var cpu = RuntimeInformation.OSArchitecture switch
            {
                Architecture.Arm64 => "arm64",
                Architecture.X64 => "x64",
                var other => other.ToString().ToLowerInvariant(),
            };
            return $"{system}-{cpu}";
        }
    }

    public static XemuPlatform Current =>
        Platforms.TryGetValue(CurrentId, out var platform)
            ? platform
            : throw new PlatformNotSupportedException($"xemu is not supported on {CurrentId}.");
}
