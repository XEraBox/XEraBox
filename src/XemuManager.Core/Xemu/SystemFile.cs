namespace XemuManager.Core.Xemu;

/// <summary>
/// The files xemu can't start without. The user dumps them from their own console.
/// (The EEPROM is not here: xemu creates it by itself.)
/// </summary>
public static class SystemFile
{
    public const string BootRom = "mcpx";
    public const string Bios = "bios";
    public const string HardDisk = "hdd";

    /// <returns>Why the file can't be right, or null if it looks right.</returns>
    public static string? Check(string kind, string path)
    {
        if (!File.Exists(path))
            return "The file doesn't exist.";

        var size = new FileInfo(path).Length;
        return kind switch
        {
            BootRom when size != 512 =>
                $"The MCPX boot ROM is exactly 512 bytes. This file is {size:N0} bytes.",
            Bios when size is not (262_144 or 524_288 or 1_048_576) =>
                $"A BIOS is 256 KB, 512 KB or 1 MB. This file is {size:N0} bytes.",
            HardDisk when size < 1_048_576 =>
                "This file is too small to be a hard disk image.",
            _ => null,
        };
    }
}
