namespace XemuManager.Core;

/// <summary>Where the app keeps its files.</summary>
public static class AppPaths
{
    /// <summary>The folder the app runs from.</summary>
    public static string Home { get; } = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    /// <summary>Where version 0.1.0 kept everything.</summary>
    private static readonly string OldData = Path.Combine(
        OperatingSystem.IsMacOS()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support")
            : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "XemuManager");

    /// <summary>
    /// The database, covers, settings and xemu itself live under this folder: "Data" next to
    /// the app, so the whole app folder can be copied to another drive or computer.
    /// </summary>
    public static string Data => _data ??= DataFolder.Choose(Home, OldData);

    // Worked out on first use, so the first-run screen can ask before anything is created
    private static string? _data;

    /// <summary>True on the very first start: nothing chosen and nothing saved yet.</summary>
    public static bool NeedsSetup => DataFolder.NeedsSetup(Home, OldData);

    /// <summary>False in a folder the app can't write to, such as Program Files.</summary>
    public static bool CanBePortable => DataFolder.CanWrite(Home);

    /// <summary>The user's choice. Only before <see cref="Data"/> is used for the first time.</summary>
    public static void Choose(bool portable)
    {
        DataFolder.SaveChoice(Home, OldData, portable);
        _data = null;
    }
}
