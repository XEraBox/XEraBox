using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using XemuManager.Core;
using XemuManager.Core.Sync;

namespace XemuManager.Ui.Platform;

/// <summary>
/// Sign in with a cloud service in the user's own browser (OAuth for installed apps, with PKCE).
/// The app never sees the password. It keeps a token, encrypted for this Windows user, that opens only
/// this app's own folder. The keys of the app registration come from cloud-client.json (see README).
/// </summary>
public abstract class OAuthAccount : ICloudAccount
{
    private readonly HttpClient _http = new();
    private readonly string _tokenPath;
    private string _accessToken = "";
    private DateTime _expires;

    protected OAuthAccount(string tokenName) => _tokenPath = Path.Combine(AppPaths.Data, tokenName);

    public abstract string Name { get; }
    public abstract bool IsAvailable { get; }
    public bool IsSignedIn => IsAvailable && File.Exists(_tokenPath);
    public abstract ICloudStore Store { get; }

    protected abstract string AuthorizeUrl { get; }
    protected abstract string TokenUrl { get; }
    protected abstract string ClientId { get; }
    protected abstract int Port { get; }                       // 0: any free port
    protected abstract string ExtraAuthorizeQuery { get; }
    protected abstract void AddClientSecret(Dictionary<string, string> form);

    /// <summary>The browser's address for the keys file: next to the app, or in the data folder.</summary>
    protected static JsonElement? ReadClient(string name)
    {
        foreach (var folder in new[] { AppContext.BaseDirectory, AppPaths.Data })
        {
            var path = Path.Combine(folder, "cloud-client.json");
            if (!File.Exists(path))
                continue;
            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(path));
                if (json.RootElement.TryGetProperty(name, out var entry))
                    return entry.Clone();
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                // A damaged keys file means sign-in is not offered
            }
        }
        return null;
    }

    public async Task SignInAsync(CancellationToken cancel = default)
    {
        if (!IsAvailable)
            throw new InvalidOperationException($"{Name} sign-in is not set up in this build.");

        var verifier = Base64Url(RandomNumberGenerator.GetBytes(48));
        var state = Base64Url(RandomNumberGenerator.GetBytes(16));
        var listener = new TcpListener(IPAddress.Loopback, Port);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var redirect = $"http://localhost:{port}/";
            var url = $"{AuthorizeUrl}?client_id={Uri.EscapeDataString(ClientId)}&redirect_uri={Uri.EscapeDataString(redirect)}"
                + $"&response_type=code&state={state}{ExtraAuthorizeQuery}"
                + $"&code_challenge={Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))}&code_challenge_method=S256";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(TimeSpan.FromMinutes(3));
            var code = await ReceiveCodeAsync(listener, state, limit.Token);

            var form = new Dictionary<string, string>
            {
                ["client_id"] = ClientId, ["code"] = code, ["code_verifier"] = verifier,
                ["grant_type"] = "authorization_code", ["redirect_uri"] = redirect,
            };
            AddClientSecret(form);
            var token = await TokenAsync(form, cancel);
            var refresh = token.TryGetProperty("refresh_token", out var r) ? r.GetString() : null;
            if (refresh is null)
                throw new InvalidOperationException($"{Name} did not return a lasting sign-in.");

            Directory.CreateDirectory(Path.GetDirectoryName(_tokenPath)!);
            File.WriteAllBytes(_tokenPath, Protect(Encoding.UTF8.GetBytes(refresh), true));
        }
        finally
        {
            listener.Stop();
        }
    }

    public void SignOut()
    {
        if (File.Exists(_tokenPath))
            File.Delete(_tokenPath);
        _accessToken = "";
    }

    // The browser comes back to this computer with the code. Other requests (a favicon) are ignored.
    private static async Task<string> ReceiveCodeAsync(TcpListener listener, string state, CancellationToken cancel)
    {
        while (true)
        {
            using var client = await listener.AcceptTcpClientAsync(cancel);
            await using var stream = client.GetStream();
            var request = await new StreamReader(stream, Encoding.ASCII).ReadLineAsync(cancel);
            var target = request?.Split(' ') is { Length: > 1 } parts ? parts[1] : "";
            var query = target.Contains('?')
                ? target[(target.IndexOf('?') + 1)..].Split('&').Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
                    .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]))
                : new Dictionary<string, string>();
            var ours = query.GetValueOrDefault("state") == state;

            var text = !ours ? "Not found" : query.ContainsKey("code") ? "Signed in. You can close this tab and go back to XEraBox."
                : "Sign-in was cancelled. You can close this tab.";
            var response = $"HTTP/1.1 {(ours ? "200 OK" : "404 Not Found")}\r\nContent-Type: text/plain; charset=utf-8\r\n"
                + $"Content-Length: {Encoding.UTF8.GetByteCount(text)}\r\nConnection: close\r\n\r\n{text}";
            await stream.WriteAsync(Encoding.UTF8.GetBytes(response), cancel);

            if (ours)
                return query.GetValueOrDefault("code") ?? throw new OperationCanceledException("Sign-in was cancelled.");
        }
    }

    protected async Task<string> AccessTokenAsync(CancellationToken cancel)
    {
        if (_accessToken.Length > 0 && DateTime.UtcNow < _expires)
            return _accessToken;
        if (!IsSignedIn)
            throw new InvalidOperationException($"Sign in with {Name} first.");

        var form = new Dictionary<string, string>
        {
            ["client_id"] = ClientId, ["grant_type"] = "refresh_token",
            ["refresh_token"] = Encoding.UTF8.GetString(Protect(File.ReadAllBytes(_tokenPath), false)),
        };
        AddClientSecret(form);
        var token = await TokenAsync(form, cancel);
        _expires = DateTime.UtcNow.AddSeconds(token.GetProperty("expires_in").GetInt32() - 60);
        return _accessToken = token.GetProperty("access_token").GetString()!;
    }

    private async Task<JsonElement> TokenAsync(Dictionary<string, string> form, CancellationToken cancel)
    {
        using var response = await _http.PostAsync(TokenUrl, new FormUrlEncodedContent(form), cancel);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"{Name} refused the sign-in. Sign out and sign in again.");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
        return json.RootElement.Clone();
    }

    private static string Base64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // The token is stored encrypted. Windows: its own data protection (only this user on this computer can read
    // it back). macOS and Linux: AES with a random key kept in a file only this user can read.
    private static byte[] Protect(byte[] data, bool encrypt) =>
        OperatingSystem.IsWindows() ? WindowsProtect(data, encrypt) : FileKeyProtect(data, encrypt);

    private static byte[] FileKeyProtect(byte[] data, bool encrypt)
    {
        var keyPath = Path.Combine(AppPaths.Data, "token.key");
        byte[] key;
        if (File.Exists(keyPath))
            key = File.ReadAllBytes(keyPath);
        else
        {
            key = RandomNumberGenerator.GetBytes(32);
            Directory.CreateDirectory(AppPaths.Data);
            File.WriteAllBytes(keyPath, key);
            File.SetUnixFileMode(keyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        using var aes = new AesGcm(key, 16);
        if (encrypt)
        {
            var nonce = RandomNumberGenerator.GetBytes(12);
            var cipher = new byte[data.Length];
            var tag = new byte[16];
            aes.Encrypt(nonce, data, cipher, tag);
            return [.. nonce, .. tag, .. cipher];
        }

        var plain = new byte[data.Length - 28];
        aes.Decrypt(data.AsSpan(0, 12), data.AsSpan(28), data.AsSpan(12, 16), plain);
        return plain;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static byte[] WindowsProtect(byte[] data, bool encrypt)
    {
        var input = new Blob { Length = data.Length, Data = Marshal.AllocHGlobal(data.Length) };
        var output = default(Blob);
        try
        {
            Marshal.Copy(data, 0, input.Data, data.Length);
            var ok = encrypt
                ? CryptProtectData(ref input, null, 0, 0, 0, 1, ref output)
                : CryptUnprotectData(ref input, 0, 0, 0, 0, 1, ref output);
            if (!ok)
                throw new CryptographicException("Windows could not protect the sign-in token.");
            var result = new byte[output.Length];
            Marshal.Copy(output.Data, result, 0, output.Length);
            return result;
        }
        finally
        {
            Marshal.FreeHGlobal(input.Data);
            if (output.Data != 0)
                LocalFree(output.Data);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Blob { public int Length; public nint Data; }

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptProtectData(ref Blob input, string? description, nint entropy, nint reserved, nint prompt, int flags, ref Blob output);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref Blob input, nint description, nint entropy, nint reserved, nint prompt, int flags, ref Blob output);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint memory);
}

/// <summary>"google": { "client_id": "...", "client_secret": "..." } from a Desktop-app OAuth client.</summary>
public sealed class GoogleAccount : OAuthAccount
{
    private readonly JsonElement? _client = ReadClient("google");

    public GoogleAccount() : base("google.token") => Store = new GoogleDriveStore(AccessTokenAsync);

    public override string Name => "Google Drive";
    public override bool IsAvailable => _client is not null;
    public override ICloudStore Store { get; }

    protected override string AuthorizeUrl => "https://accounts.google.com/o/oauth2/v2/auth";
    protected override string TokenUrl => "https://oauth2.googleapis.com/token";
    protected override string ClientId => _client!.Value.GetProperty("client_id").GetString()!;
    protected override int Port => 0;
    protected override string ExtraAuthorizeQuery =>
        "&scope=" + Uri.EscapeDataString("https://www.googleapis.com/auth/drive.appdata") + "&access_type=offline&prompt=consent";

    protected override void AddClientSecret(Dictionary<string, string> form) =>
        form["client_secret"] = _client!.Value.GetProperty("client_secret").GetString()!;
}

/// <summary>
/// "dropbox": { "app_key": "..." } from a Dropbox app with the "App folder" type. It needs no secret.
/// Its redirect address http://localhost:53682/ must be added in the app's settings on Dropbox.
/// </summary>
public sealed class DropboxAccount : OAuthAccount
{
    private readonly JsonElement? _client = ReadClient("dropbox");

    public DropboxAccount() : base("dropbox.token") => Store = new DropboxStore(AccessTokenAsync);

    public override string Name => "Dropbox";
    public override bool IsAvailable => _client is not null;
    public override ICloudStore Store { get; }

    protected override string AuthorizeUrl => "https://www.dropbox.com/oauth2/authorize";
    protected override string TokenUrl => "https://api.dropboxapi.com/oauth2/token";
    protected override string ClientId => _client!.Value.GetProperty("app_key").GetString()!;
    protected override int Port => 53682;
    protected override string ExtraAuthorizeQuery => "&token_access_type=offline";

    protected override void AddClientSecret(Dictionary<string, string> form)
    {
        // PKCE: no secret
    }
}
