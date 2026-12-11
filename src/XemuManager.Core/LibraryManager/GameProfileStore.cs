using System.Text.Json;
using XemuManager.Core.Data;
using XemuManager.Core.Xemu;

namespace XemuManager.Core.LibraryManager;

/// <summary>What the user did with a game: its settings, play time and favorite mark.</summary>
public class GameProfileStore(LibraryDatabase database)
{
    // Title ID and disc, not the file path: moving or renaming the file keeps the profile
    public static string KeyOf(XboxMetaData game) => $"{game.TitleId}-{game.DiscNumber}";

    public GameProfile Load(string key)
    {
        using var db = database.Open();
        return db.Profiles.Find(key) ?? new GameProfile { Key = key };
    }

    /// <returns>Every saved profile, by its key.</returns>
    public Dictionary<string, GameProfile> LoadAll()
    {
        using var db = database.Open();
        return db.Profiles.ToDictionary(p => p.Key);
    }

    public void Save(GameProfile profile)
    {
        using var db = database.Open();
        if (db.Profiles.Any(p => p.Key == profile.Key))
            db.Profiles.Update(profile);
        else
            db.Profiles.Add(profile);
        db.SaveChanges();
    }

    /// <returns>The game's own settings, or null if it never had any.</returns>
    public static GameSettings? SettingsOf(GameProfile profile) =>
        profile.SettingsJson is null ? null : JsonSerializer.Deserialize<GameSettings>(profile.SettingsJson);

    public static string ToJson(GameSettings settings) => JsonSerializer.Serialize(settings);
}
