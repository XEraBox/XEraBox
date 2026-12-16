namespace XemuManager.Core;

/// <summary>
/// How paths are saved, so they still work when a USB drive gets another letter:
/// inside the app folder "Games\\a.iso"; elsewhere on the app's drive "\\Games\\a.iso"
/// (not for the Windows drive); anything else as a full path.
/// </summary>
public static class PortablePath
{
    private static readonly string? SystemRoot = Path.GetPathRoot(Environment.SystemDirectory);

    public static string Store(string path) => Store(path, AppPaths.Home, SystemRoot);

    public static string Resolve(string stored) => Resolve(stored, AppPaths.Home);

    public static string Store(string path, string home, string? systemRoot)
    {
        if (!Path.IsPathFullyQualified(path))
            return path;

        var full = Path.GetFullPath(path);
        var inside = Path.TrimEndingDirectorySeparator(home) + Path.DirectorySeparatorChar;
        if (full.StartsWith(inside, StringComparison.OrdinalIgnoreCase) && full.Length > inside.Length)
            return full[inside.Length..];

        var root = Path.GetPathRoot(full)!;
        var sameDrive = root.Equals(Path.GetPathRoot(home), StringComparison.OrdinalIgnoreCase);
        var windowsDrive = root.Equals(systemRoot, StringComparison.OrdinalIgnoreCase);
        // "C:\\" style only: a network share keeps its full path
        return sameDrive && !windowsDrive && root.Length == 3
            ? Path.DirectorySeparatorChar + full[root.Length..]
            : full;
    }

    public static string Resolve(string stored, string home)
    {
        if (Path.IsPathFullyQualified(stored))
            return stored;

        return stored.StartsWith(Path.DirectorySeparatorChar)
            ? Path.Combine(Path.GetPathRoot(home)!, stored.TrimStart(Path.DirectorySeparatorChar))
            : Path.GetFullPath(Path.Combine(home, stored));
    }
}
