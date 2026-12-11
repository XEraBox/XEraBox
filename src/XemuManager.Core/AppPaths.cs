namespace XemuManager.Core;

/// <summary>Where the app keeps its files.</summary>
public static class AppPaths
{
    /// <summary>The database, covers, settings and xemu itself live under this folder.</summary>
    public static string Data { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "XemuManager");
}
