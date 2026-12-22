using System.Diagnostics;
using System.IO.Compression;
using XemuManager.Core.DownloadManager.Exceptions;

namespace XemuManager.Core.DownloadManager.Installation;

public static class PackageInstaller
{
    public static async Task InstallAsync(
        string filePath,
        string destinationDirectory,
        CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(filePath);

        if (string.Equals(extension, ".zip", StringComparison.OrdinalIgnoreCase))
        {
            await Task.Run(
                () => ZipFile.ExtractToDirectory(filePath, destinationDirectory, overwriteFiles: true),
                cancellationToken);

            File.Delete(filePath);
            MakeProgramsRunnable(destinationDirectory);
        }
        else if (extension.Equals(".xz", StringComparison.OrdinalIgnoreCase) ||
                 extension.Equals(".gz", StringComparison.OrdinalIgnoreCase) ||
                 extension.Equals(".tgz", StringComparison.OrdinalIgnoreCase) ||
                 extension.Equals(".tar", StringComparison.OrdinalIgnoreCase))
        {
            // .NET can't read these; every Linux and macOS has tar
            Directory.CreateDirectory(destinationDirectory);
            await RunTarAsync(filePath, destinationDirectory, cancellationToken);
            File.Delete(filePath);
            MakeProgramsRunnable(destinationDirectory);
        }
        else if (string.Equals(extension, ".AppImage", StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(destinationDirectory);
            var targetPath = Path.Combine(destinationDirectory, Path.GetFileName(filePath));

            File.Move(filePath, targetPath, overwrite: true);

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(targetPath, File.GetUnixFileMode(targetPath) | UnixFileMode.UserExecute);
            }
        }
        else
        {
            throw new DownloadException(DownloadError.UnexpectedContent);
        }
    }

    private static async Task RunTarAsync(string archive, string destination, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo("tar") { UseShellExecute = false, RedirectStandardError = true };
        foreach (var argument in new[] { "-xf", archive, "-C", destination })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new DownloadException(DownloadError.UnexpectedContent);
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
            throw new DownloadException(DownloadError.UnexpectedContent);
    }

    // A zip made on another system may not carry the "run this" permission: give it to the programs inside
    // macOS apps, and to Linux programs that sit at the top of the folder.
    private static void MakeProgramsRunnable(string folder)
    {
        if (OperatingSystem.IsWindows() || !Directory.Exists(folder))
            return;

        var programs = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(file => file.Contains(Path.Combine("Contents", "MacOS") + Path.DirectorySeparatorChar,
                               StringComparison.Ordinal) ||
                           (Path.GetDirectoryName(file) == folder && !Path.HasExtension(file)));
        foreach (var program in programs)
        {
            try
            {
                File.SetUnixFileMode(program, File.GetUnixFileMode(program) | UnixFileMode.UserExecute);
            }
            catch (IOException)
            {
                // A file we can't change is not one we need to run
            }
        }
    }
}
