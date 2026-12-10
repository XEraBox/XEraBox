namespace XemuManager.Core.DownloadManager.FileDownloader;

/// <param name="Received">Bytes downloaded so far.</param>
/// <param name="Total">Size of the file, or null if the server didn't say.</param>
public record DownloadProgress(long Received, long? Total);
