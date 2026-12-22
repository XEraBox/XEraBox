using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace XemuManager.Core.Sync;

/// <summary>
/// The files that travel to the cloud, read once so the fingerprint and the archive always agree.
/// Names use '/' and are relative: "preferences.json", "profiles.json", "covers/xxxx.jpg".
/// </summary>
public sealed record ProfileBundle(IReadOnlyList<(string Name, byte[] Data, DateTime Written)> Files)
{
    public bool IsEmpty => Files.Count == 0;

    public DateTimeOffset Modified => IsEmpty ? default : new DateTimeOffset(Files.Max(f => f.Written), TimeSpan.Zero);

    public string Hash
    {
        get
        {
            var list = new StringBuilder();
            foreach (var (name, data, _) in Files.OrderBy(f => f.Name, StringComparer.Ordinal))
                list.Append(name).Append('\n').Append(Convert.ToHexString(SHA256.HashData(data))).Append('\n');
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(list.ToString())));
        }
    }

    public byte[] Pack()
    {
        var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
            foreach (var (name, data, written) in Files)
            {
                var entry = zip.CreateEntry(name);
                entry.LastWriteTime = new DateTimeOffset(written, TimeSpan.Zero);
                using var stream = entry.Open();
                stream.Write(data);
            }
        return memory.ToArray();
    }

    public static ProfileBundle Unpack(byte[] archive)
    {
        var files = new List<(string, byte[], DateTime)>();
        using var zip = new ZipArchive(new MemoryStream(archive));
        foreach (var entry in zip.Entries.Where(e => e.Length > 0 || !e.FullName.EndsWith('/')))
        {
            // An entry must stay inside the data folder
            if (entry.FullName.Contains("..") || Path.IsPathRooted(entry.FullName))
                throw new InvalidDataException("The profile in the cloud is damaged.");
            using var stream = entry.Open();
            var data = new MemoryStream();
            stream.CopyTo(data);
            files.Add((entry.FullName, data.ToArray(), entry.LastWriteTime.UtcDateTime));
        }
        return new(files);
    }
}
