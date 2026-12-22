using System.Text.Json;

namespace XemuManager.Core.LibraryManager;

/// <summary>
/// Names of Xbox 360 games. The disc does not hold a readable name, so it comes from the title ID,
/// from the Xbox 360 database kept by the Xenia Manager project (https://github.com/xenia-manager/x360db).
/// Found names are saved, so each title is asked for once.
/// </summary>
public class X360Names(HttpClient http)
{
    private const string Source = "https://raw.githubusercontent.com/xenia-manager/x360db/main/titles";

    private static readonly object Lock = new();
    private static Dictionary<string, string>? _names;

    private static string File_ => Path.Combine(AppPaths.Data, "x360-names.json");

    /// <returns>The saved name of this title, or null.</returns>
    public static string? Cached(string titleId)
    {
        lock (Lock)
            return Names().TryGetValue(titleId.ToUpperInvariant(), out var name) ? name : null;
    }

    /// <returns>The name, asked for online if it is not saved yet; null if there is none.</returns>
    public async Task<string?> GetAsync(string titleId, CancellationToken cancellationToken = default)
    {
        if (Cached(titleId) is { } saved)
            return saved;

        try
        {
            using var response = await http.GetAsync($"{Source}/{titleId.ToUpperInvariant()}/info.json", cancellationToken);
            if (!response.IsSuccessStatusCode)
                return null;

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var title = json.RootElement.GetProperty("title");
            var name = (title.TryGetProperty("reduced", out var reduced) ? reduced.GetString() : null)
                       ?? title.GetProperty("full").GetString();
            if (string.IsNullOrWhiteSpace(name))
                return null;

            lock (Lock)
            {
                Names()[titleId.ToUpperInvariant()] = name;
                Directory.CreateDirectory(Path.GetDirectoryName(File_)!);
                System.IO.File.WriteAllText(File_, JsonSerializer.Serialize(Names()));
            }
            return name;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException
                                       or IOException or TaskCanceledException)
        {
            return null;   // no name is not worth an error; we try again next time
        }
    }

    private static Dictionary<string, string> Names()
    {
        if (_names is not null)
            return _names;
        try
        {
            _names = System.IO.File.Exists(File_)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(File_)) ?? []
                : [];
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            _names = [];
        }
        return _names;
    }
}
