namespace XemuManager.Core;

public static class DataFolder
{
    private const string Database = "xemumanager.db";

    // Next to the app: which of the two places the user picked
    private const string ChoiceFile = "storage.txt";
    private const string Normal = "windows";

    /// <returns>
    /// "Data" inside the app folder. The first time, the files of an older version are
    /// copied there. If the app folder can't be written to (e.g. Program Files), or the
    /// copy fails, the old place is used.
    /// </returns>
    public static string Choose(string home, string oldData)
    {
        var data = Path.Combine(home, "Data");
        if (!CanWrite(home) || Choice(home) == Normal)
            return oldData;

        try
        {
            CopyOld(oldData, data);
            return data;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // We try again next time; until then nothing the user has is lost
            return oldData;
        }
    }

    public static bool NeedsSetup(string home, string oldData) =>
        Choice(home) is null &&
        !File.Exists(Path.Combine(home, "Data", Database)) &&
        !File.Exists(Path.Combine(oldData, Database));

    /// <summary>Remembers the choice. Data in the other place is copied over, never removed.</summary>
    public static void SaveChoice(string home, string oldData, bool portable)
    {
        if (!CanWrite(home))
            return;

        if (!portable)
            CopyOld(Path.Combine(home, "Data"), oldData);
        File.WriteAllText(Path.Combine(home, ChoiceFile), portable ? "portable" : Normal);
    }

    private static string? Choice(string home)
    {
        var file = Path.Combine(home, ChoiceFile);
        return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
    }

    // Copied, not moved: the old folder stays as a backup
    private static void CopyOld(string from, string to)
    {
        if (!File.Exists(Path.Combine(from, Database)))
            return;
        if (Directory.Exists(to) && Directory.EnumerateFileSystemEntries(to).Any())
            return;

        // Under another name until it is complete, so half a copy is never used
        var partial = to + ".tmp";
        if (Directory.Exists(partial))
            Directory.Delete(partial, recursive: true);
        Directory.CreateDirectory(partial);

        foreach (var directory in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(partial, Path.GetRelativePath(from, directory)));
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(partial, Path.GetRelativePath(from, file)));

        if (Directory.Exists(to))
            Directory.Delete(to);
        Directory.Move(partial, to);
    }

    public static bool CanWrite(string directory)
    {
        try
        {
            var probe = Path.Combine(directory, Path.GetRandomFileName());
            using (File.Create(probe, 1, FileOptions.DeleteOnClose))
            {
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
