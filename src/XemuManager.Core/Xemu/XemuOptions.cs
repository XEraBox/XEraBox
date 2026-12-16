namespace XemuManager.Core.Xemu;

/// <summary>
/// Settings for installing xemu, bound from the "Xemu" configuration section.
/// appsettings.json ships the release info; the user's settings.json can override InstallDirectory.
/// </summary>
public class XemuOptions
{
    public const string SectionName = "Xemu";

    public string InstallDirectory { get; set; } = Path.Combine(AppPaths.Data, "xemu");

    /// <summary>Where per-game config files go. Null means next to the install folder.</summary>
    public string? ConfigsDirectory { get; set; }

    public XemuReleaseOptions Release { get; set; } = new();
}

public class XemuReleaseOptions
{
    public string Owner { get; set; } = "";
    public string Repo { get; set; } = "";
}
