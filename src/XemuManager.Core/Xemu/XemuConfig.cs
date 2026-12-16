using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Options;
using Tomlyn;
using Tomlyn.Model;
using XemuManager.Core.LibraryManager;

namespace XemuManager.Core.Xemu;

/// <summary>
/// Writes xemu's config files (TOML). xemu has no per-game settings, so each game
/// with its own settings gets its own file, passed with -config_path:
/// the global file, with that game's settings written on top.
/// </summary>
public class XemuConfig(IOptions<XemuOptions> options, LibraryDatabase database)
{
    private static readonly (string Kind, string Key)[] SystemFiles =
    [
        (SystemFile.BootRom, "sys.files.bootrom_path"),
        (SystemFile.Bios, "sys.files.flashrom_path"),
        (SystemFile.HardDisk, "sys.files.hdd_path"),
    ];

    /// <summary>The settings every game uses unless it has its own. Next to xemu.exe.</summary>
    public string GlobalPath => Path.Combine(options.Value.InstallDirectory, "xemu.toml");

    private string GamesDirectory =>
        options.Value.ConfigsDirectory ?? Path.Combine(options.Value.InstallDirectory, "..", "configs");

    /// <summary>The current global settings, used as the starting point for a game.</summary>
    public GameSettings ReadGlobal()
    {
        var table = Load(GlobalPath);
        var settings = new GameSettings();

        foreach (var (property, key) in Mapped())
        {
            if (Get(table, key) is not { } value)
                continue;
            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (value is IConvertible)
                property.SetValue(settings, Convert.ChangeType(value, type, CultureInfo.InvariantCulture));
        }

        return settings;
    }

    /// <summary>Writes the config file a game should start with.</summary>
    /// <param name="gameKey">Identifies the game; used as the file name.</param>
    /// <param name="settings">The game's own settings, or null to use the global ones.</param>
    /// <returns>The path to pass to xemu.</returns>
    public string Prepare(string gameKey, GameSettings? settings)
    {
        var global = Load(GlobalPath);
        // The system files chosen in the app, and no first-run screen
        Set(global, "general.show_welcome", false);
        foreach (var (kind, key) in SystemFiles)
            if (new PathStore(database, kind).First() is { } path)
                Set(global, key, path);
        RepairEeprom(global);
        Save(GlobalPath, global);

        if (settings is null)
            return GlobalPath;

        foreach (var (property, key) in Mapped())
            if (property.GetValue(settings) is { } value)
                Set(global, key, value is int number ? (long)number : value);

        var gamePath = Path.GetFullPath(Path.Combine(GamesDirectory, gameKey + ".toml"));
        Save(gamePath, global);
        return gamePath;
    }

    // xemu saves the full path of its EEPROM; after a folder moved, the one next to xemu counts
    private void RepairEeprom(TomlTable config)
    {
        const string key = "sys.files.eeprom_path";
        var own = Path.Combine(options.Value.InstallDirectory, "eeprom.bin");
        if (Get(config, key) is string path && !XemuFolder.SameFolder(path, own) && File.Exists(own))
            Set(config, key, own);
    }

    /// <returns>Names of the system files that are neither chosen here nor set in xemu.</returns>
    public List<string> MissingSystemFiles()
    {
        var global = Load(GlobalPath);
        return SystemFiles
            .Where(file =>
            {
                var path = new PathStore(database, file.Kind).First()
                           ?? Get(global, file.Key) as string;
                return string.IsNullOrEmpty(path) || !File.Exists(path);
            })
            .Select(file => SystemFile.NameOf(file.Kind))
            .ToList();
    }

    private static IEnumerable<(PropertyInfo Property, string Key)> Mapped() =>
        typeof(GameSettings).GetProperties()
            .Select(p => (Property: p, Attribute: p.GetCustomAttribute<TomlKeyAttribute>()))
            .Where(x => x.Attribute is not null)
            .Select(x => (x.Property, x.Attribute!.Key));

    private static TomlTable Load(string path) =>
        File.Exists(path) ? Toml.ToModel(File.ReadAllText(path)) : new TomlTable();

    private static void Save(string path, TomlTable table)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, Toml.FromModel(table));
    }

    // "display.window.vsync" means: table display, inside it table window, key vsync
    private static object? Get(TomlTable table, string key)
    {
        var parts = key.Split('.');
        foreach (var part in parts[..^1])
        {
            if (!table.TryGetValue(part, out var child) || child is not TomlTable next)
                return null;
            table = next;
        }
        return table.TryGetValue(parts[^1], out var value) ? value : null;
    }

    private static void Set(TomlTable table, string key, object value)
    {
        var parts = key.Split('.');
        foreach (var part in parts[..^1])
        {
            if (!table.TryGetValue(part, out var child) || child is not TomlTable next)
                table[part] = next = new TomlTable();
            table = next;
        }
        table[parts[^1]] = value;
    }
}
