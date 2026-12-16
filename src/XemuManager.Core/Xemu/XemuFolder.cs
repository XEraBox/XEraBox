namespace XemuManager.Core.Xemu;

/// <summary>Moving the emulator to a folder the user picked.</summary>
public static class XemuFolder
{
    /// <summary>
    /// A folder that already has other things in it gets an "xemu" folder inside,
    /// so xemu's files are never mixed with the user's.
    /// </summary>
    public static string Target(string picked)
    {
        var executable = Path.Combine(picked, XemuPlatform.Current.Executable);
        return File.Exists(executable) || !Directory.Exists(picked) ||
               !Directory.EnumerateFileSystemEntries(picked).Any()
            ? picked
            : Path.Combine(picked, "xemu");
    }

    /// <summary>
    /// Copies xemu's own files. The old folder is left alone, and nothing is
    /// copied over an xemu that is already in the new folder.
    /// </summary>
    /// <returns>True if files were copied.</returns>
    public static bool Copy(string from, string to)
    {
        var executable = XemuPlatform.Current.Executable;
        if (SameFolder(from, to) || !File.Exists(Path.Combine(from, executable)) ||
            File.Exists(Path.Combine(to, executable)))
            return false;

        Directory.CreateDirectory(to);
        string[] names = ["version.txt", "xemu.toml", "eeprom.bin", "LICENSE.txt", "shader_cache_list"];
        var files = names.Select(name => Path.Combine(from, name))
            .Concat(Directory.EnumerateFiles(from, "*.dll"))
            .Where(File.Exists);
        foreach (var file in files)
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)), overwrite: true);

        var shaders = Path.Combine(from, "shaders");
        if (Directory.Exists(shaders))
            foreach (var file in Directory.EnumerateFiles(shaders, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(to, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }

        // Last: if anything above failed, the new folder doesn't look installed
        File.Copy(Path.Combine(from, executable), Path.Combine(to, executable));
        return true;
    }

    public static bool SameFolder(string a, string b) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(a))
            .Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);
}
