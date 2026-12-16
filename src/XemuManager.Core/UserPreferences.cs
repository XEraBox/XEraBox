using System.Text.Json;

namespace XemuManager.Core;

/// <summary>Small choices such as language and theme, saved with the rest of the data.</summary>
public class UserPreferences(string path)
{
    private Dictionary<string, string>? _values;

    private Dictionary<string, string> Values => _values ??= Load();

    public bool Has(string key) => Values.ContainsKey(key);

    public string? Get(string key) => Values.GetValueOrDefault(key);

    public void Set(string key, string value)
    {
        Values[key] = value;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(Values));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A choice that isn't remembered is not worth a crash
        }
    }

    private Dictionary<string, string> Load()
    {
        try
        {
            if (File.Exists(path))
                return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // A damaged file means the defaults
        }
        return [];
    }
}
