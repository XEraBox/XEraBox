using XemuManager.Core.Localization;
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

    /// <returns>The name shown to the user.</returns>
    public static string NameOf(string kind) => Loc.T(kind switch
    {
        BootRom => "Setup.BootRom",
        Bios => "Setup.Bios",
        _ => "Setup.HardDisk",
    });

    /// <returns>Why the file can't be right, or null if it looks right.</returns>
    public static string? Check(string kind, string path)
    {
        if (!File.Exists(path))
            return Loc.T("Setup.Missing");

        var size = new FileInfo(path).Length;
        return kind switch
        {
            BootRom when size != 512 =>
                Loc.T("Setup.WrongBootRom", size),
            Bios when size is not (262_144 or 524_288 or 1_048_576) =>
                Loc.T("Setup.WrongBios", size),
            HardDisk when size < 1_048_576 =>
                Loc.T("Setup.WrongHardDisk"),
            _ => null,
        };
    }
}
