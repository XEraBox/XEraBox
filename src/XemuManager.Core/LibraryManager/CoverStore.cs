using System.Collections.Concurrent;
using System.Globalization;

namespace XemuManager.Core.LibraryManager;

/// <summary>
/// Box art for games, kept on disk. It comes from xdb, the xemu project's game database
/// (https://github.com/xemu-project/xdb), unless the user chose their own picture.
/// </summary>
public class CoverStore(HttpClient http)
{
    private const string Source = "https://raw.githubusercontent.com/xemu-project/xdb/main/titles";

    // Games xdb has no cover for, so we don't ask again until the app restarts
    private static readonly ConcurrentDictionary<string, bool> NotAvailable = new();

    private readonly string _directory = Path.Combine(AppPaths.Data, "covers");

    /// <returns>The picture saved for this game, the user's own first, or null.</returns>
    public string? Find(string titleId)
    {
        if (FindCustom(titleId) is { } custom)
            return custom;

        var downloaded = Path.Combine(_directory, titleId + ".jpg");
        return File.Exists(downloaded) ? downloaded : null;
    }

    public bool HasCustom(string titleId) => FindCustom(titleId) is not null;

    /// <summary>Downloads the cover if we don't have one yet.</summary>
    /// <returns>The saved picture, or null if there is none or there is no connection.</returns>
    public async Task<string?> GetAsync(string titleId, bool xbox360 = false, CancellationToken cancellationToken = default)
    {
        if (Find(titleId) is { } saved)
            return saved;
        if (NotAvailable.ContainsKey(titleId) || (xbox360 ? Url360(titleId) : UrlFor(titleId)) is not { } url)
            return null;

        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                NotAvailable[titleId] = true;
            if (!response.IsSuccessStatusCode)
                return null;

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            Directory.CreateDirectory(_directory);
            var path = Path.Combine(_directory, titleId + ".jpg");
            // Written under another name first, so a half-written file is never used as the cover
            var partial = path + ".part";
            await File.WriteAllBytesAsync(partial, bytes, cancellationToken);
            File.Move(partial, path, overwrite: true);
            return path;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException
                                       or UnauthorizedAccessException or TaskCanceledException)
        {
            // No cover is not worth an error message; we try again next time
            return null;
        }
    }

    /// <summary>Uses the user's own picture for this game.</summary>
    public void SetCustom(string titleId, string imagePath)
    {
        RemoveCustom(titleId);
        Directory.CreateDirectory(_directory);
        // A new name each time, so the screen doesn't keep showing the old picture
        var name = $"{titleId}.custom-{DateTime.UtcNow.Ticks}{Path.GetExtension(imagePath)}";
        File.Copy(imagePath, Path.Combine(_directory, name));
    }

    public void RemoveCustom(string titleId)
    {
        while (FindCustom(titleId) is { } custom)
            File.Delete(custom);
    }

    private string? FindCustom(string titleId) =>
        Directory.Exists(_directory)
            ? Directory.EnumerateFiles(_directory, titleId + ".custom-*").FirstOrDefault()
            : null;

    /// <summary>The front cover of an Xbox 360 game, from the x360db project (kept by Xenia Manager).</summary>
    public static string? Url360(string titleId) =>
        titleId.Length == 8 && titleId.All(Uri.IsHexDigit)
            ? $"https://raw.githubusercontent.com/xenia-manager/x360db/main/titles/{titleId.ToUpperInvariant()}/artwork/boxart.jpg"
            : null;

    /// <summary>
    /// A title ID is two letters (the publisher) and a number. xdb has one folder
    /// for each: 43430007 is "CC" (Capcom), game 007.
    /// </summary>
    public static string? UrlFor(string titleId)
    {
        if (!uint.TryParse(titleId, NumberStyles.HexNumber, null, out var id))
            return null;

        var first = (char)(id >> 24);
        var second = (char)((id >> 16) & 0xFF);
        if (!char.IsAsciiLetterOrDigit(first) || !char.IsAsciiLetterOrDigit(second))
            return null;

        return $"{Source}/{first}{second}/{id & 0xFFFF:D3}/cover_front_thumbnail.jpg";
    }
}
