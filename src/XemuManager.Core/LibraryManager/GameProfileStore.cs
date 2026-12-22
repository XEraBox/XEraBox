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
        // A key that somehow got saved twice must not break the whole library: the one played longest wins
        var profiles = new Dictionary<string, GameProfile>();
        foreach (var profile in db.Profiles.AsEnumerable())
            if (!profiles.TryGetValue(profile.Key, out var other) || profile.PlayedSeconds > other.PlayedSeconds)
                profiles[profile.Key] = profile;
        return profiles;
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

    /// <returns>The Xbox 360 game's own Xenia settings, or null if it never had any.</returns>
    public static XeniaGameSettings? XeniaSettingsOf(GameProfile profile) =>
        profile.SettingsJson is null ? null : JsonSerializer.Deserialize<XeniaGameSettings>(profile.SettingsJson);

    public static string ToJson(XeniaGameSettings settings) => JsonSerializer.Serialize(settings);

    public static string ToJson(GameSettings settings) => JsonSerializer.Serialize(settings);
}
