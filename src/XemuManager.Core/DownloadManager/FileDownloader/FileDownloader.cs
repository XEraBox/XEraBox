using XemuManager.Core.DownloadManager.Exceptions;

namespace XemuManager.Core.DownloadManager.FileDownloader;

public class FileDownloader(HttpClient httpClient) : IFileDownloader
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task DownloadFileAsync(
        Uri uri,
        string destinationPath,
        CancellationToken cancellationToken = default,
        IProgress<DownloadProgress>? progress = null)
    {
        // ResponseHeadersRead: start reading right away instead of waiting for the whole file
        using var response = await _httpClient.GetAsync(
            uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;

        // Download next to the target, so a cancelled download never looks complete
        var partPath = destinationPath + ".part";
        try
        {
            await using (var stream = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var file = File.Create(partPath))
            {
                await CopyAsync(stream, file, total, progress, cancellationToken);
            }

            File.Move(partPath, destinationPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(partPath))
                File.Delete(partPath);
        }
    }

    private static async Task CopyAsync(Stream source, Stream target, long? total,
        IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
    {
        var buffer = new byte[81920];
        long received = 0;
        var lastReport = Environment.TickCount64;
        int read;

        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            received += read;

            // A few times a second is enough for a progress bar
            if (Environment.TickCount64 - lastReport >= 100)
            {
                progress?.Report(new DownloadProgress(received, total));
                lastReport = Environment.TickCount64;
            }
        }

        if (total is { } expected && received != expected)
            throw new DownloadException(DownloadError.IncompleteFile);

        progress?.Report(new DownloadProgress(received, total));
    }
}
