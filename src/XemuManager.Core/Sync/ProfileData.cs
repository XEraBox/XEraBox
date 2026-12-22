using System.Text.Json;
using XemuManager.Core.Data;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Sync;

/// <summary>
/// What gets synced: language and theme (preferences.json), every game's own settings, favorites and play
/// time (profiles.json, keyed by title ID so it fits on any computer) and the covers. Game file paths and
/// the xemu folder are left alone, because they differ from one computer to the next.
/// </summary>
public sealed class ProfileData(string dataFolder, LibraryDatabase database)
{
    private const string Preferences = "preferences.json";
    private const string Profiles = "profiles.json";
    private const string Covers = "covers/";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public string Folder => dataFolder;

    public ProfileBundle Read()
    {
        var files = new List<(string, byte[], DateTime)>();

        var preferences = Path.Combine(dataFolder, Preferences);
        if (File.Exists(preferences))
            files.Add((Preferences, File.ReadAllBytes(preferences), File.GetLastWriteTimeUtc(preferences)));

        using (var db = database.Open())
        {
            var rows = db.Profiles.AsEnumerable().OrderBy(p => p.Key, StringComparer.Ordinal).ToList();
            if (rows.Count > 0)
            {
                // Playing a game changes its profile, so the newest play marks when this side changed
                var latest = rows.Max(r => r.LastPlayedUtc) ?? new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                files.Add((Profiles, JsonSerializer.SerializeToUtf8Bytes(rows, Json), latest));
            }
        }

        var covers = Path.Combine(dataFolder, "covers");
        if (Directory.Exists(covers))
            foreach (var path in Directory.EnumerateFiles(covers).Where(p => !p.EndsWith(".part")).OrderBy(p => p, StringComparer.Ordinal))
                files.Add((Covers + Path.GetFileName(path), File.ReadAllBytes(path), File.GetLastWriteTimeUtc(path)));

        return new(files);
    }

    /// <summary>Writes the bundle into this computer's data. Profiles of games not in it are kept.</summary>
    public void Apply(ProfileBundle bundle)
    {
        foreach (var (name, data, written) in bundle.Files)
        {
            if (name == Profiles)
                continue;
            if (name != Preferences && !name.StartsWith(Covers))
                continue;   // unknown file from a newer version: ignore

            var path = Path.Combine(dataFolder, name.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data);
            File.SetLastWriteTimeUtc(path, written);
        }

        if (bundle.Files.FirstOrDefault(f => f.Name == Profiles) is { Data: { } json })
        {
            var incoming = JsonSerializer.Deserialize<List<GameProfile>>(json, Json) ?? [];
            using var db = database.Open();
            foreach (var profile in incoming)
            {
                var existing = db.Profiles.Find(profile.Key);
                if (existing is null)
                    db.Profiles.Add(profile);
                else
                    db.Entry(existing).CurrentValues.SetValues(profile);
            }
            db.SaveChanges();
        }
    }
}
