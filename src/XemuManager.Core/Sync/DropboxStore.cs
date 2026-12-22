using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace XemuManager.Core.Sync;

/// <summary>
/// Two files in this app's own folder in the user's Dropbox (Apps/XEraBox): the archive, and a small
/// description of it. Dropbox's own revision number tells whether another device uploaded first.
/// </summary>
public sealed class DropboxStore : ICloudStore
{
    private const string Api = "https://api.dropboxapi.com/2";
    private const string Content = "https://content.dropboxapi.com/2";
    private const string ArchivePath = "/xemu-manager-profile.zip";
    private const string InfoPath = "/xemu-manager-profile.json";

    private readonly Func<CancellationToken, Task<string>> _accessToken;
    private readonly HttpClient _http;

    public DropboxStore(Func<CancellationToken, Task<string>> accessToken, HttpMessageHandler? handler = null)
    {
        _accessToken = accessToken;
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.Timeout = TimeSpan.FromMinutes(5);
    }

    public async Task<CloudSave?> FindAsync(CancellationToken cancel = default)
    {
        var bytes = await TryDownloadAsync(InfoPath, cancel);
        return bytes is null ? null : JsonSerializer.Deserialize<CloudSave>(bytes);
    }

    public async Task<byte[]> DownloadAsync(CloudSave save, CancellationToken cancel = default) =>
        await TryDownloadAsync(ArchivePath, cancel) ?? throw new InvalidDataException("The profile is missing in Dropbox.");

    public async Task<bool> UploadAsync(byte[] archive, string hash, string device, DateTimeOffset modified,
        string? replaces, CancellationToken cancel = default)
    {
        var current = await FindAsync(cancel);
        if (current?.Version != replaces)
            return false;

        // "update" with the old revision fails if somebody else changed the file meanwhile; "add" fails if it exists
        var rev = await UploadFileAsync(ArchivePath, archive, replaces is null ? "add" : "update", replaces, cancel);
        if (rev is null)
            return false;

        var info = new CloudSave(hash, device, modified, rev);
        await UploadFileAsync(InfoPath, JsonSerializer.SerializeToUtf8Bytes(info), "overwrite", null, cancel);
        return true;
    }

    /// <returns>The new revision, or null when the mode did not fit (a conflict).</returns>
    private async Task<string?> UploadFileAsync(string path, byte[] data, string mode, string? revision, CancellationToken cancel)
    {
        var modeArg = new Dictionary<string, string> { [".tag"] = mode };
        if (revision is not null)
            modeArg["update"] = revision;
        var arg = JsonSerializer.Serialize(new { path, mode = modeArg, autorename = false, mute = true });
        var request = new HttpRequestMessage(HttpMethod.Post, $"{Content}/files/upload") { Content = new ByteArrayContent(data) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Headers.Add("Dropbox-API-Arg", AsciiJson(arg));
        using var response = await SendAsync(request, cancel, allowConflict: true);
        if (response.StatusCode == HttpStatusCode.Conflict)
            return null;
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
        return json.RootElement.GetProperty("rev").GetString();
    }

    private async Task<byte[]?> TryDownloadAsync(string path, CancellationToken cancel)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"{Content}/files/download");
        request.Headers.Add("Dropbox-API-Arg", AsciiJson(JsonSerializer.Serialize(new { path })));
        using var response = await SendAsync(request, cancel, allowConflict: true);
        // 409 with path/not_found: nothing uploaded yet
        return response.StatusCode == HttpStatusCode.Conflict ? null : await response.Content.ReadAsByteArrayAsync(cancel);
    }

    // HTTP headers carry ASCII only; any other character has to be written as \uXXXX
    private static string AsciiJson(string json)
    {
        var sb = new StringBuilder();
        foreach (var c in json)
            sb.Append(c < 128 ? c.ToString() : $"\\u{(int)c:x4}");
        return sb.ToString();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel, bool allowConflict = false)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _accessToken(cancel));
        var response = await _http.SendAsync(request, cancel);
        if (response.IsSuccessStatusCode || (allowConflict && response.StatusCode == HttpStatusCode.Conflict))
            return response;
        var status = response.StatusCode;
        response.Dispose();
        throw new HttpRequestException($"Dropbox answered {(int)status} {status}.", null, status);
    }
}
