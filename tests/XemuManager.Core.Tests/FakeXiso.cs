using System.Buffers.Binary;
using System.Text;

namespace XemuManager.Core.Tests;

/// <summary>Writes the smallest file the reader accepts as an Xbox game. It can't boot.</summary>
internal static class FakeXiso
{
    private const int Sector = 2048;

    public static void Write(string path, string title, uint titleId)
    {
        var image = new byte[40 * Sector];

        // Sector 32: the volume descriptor, pointing at the root table in sector 33
        var descriptor = image.AsSpan(32 * Sector, Sector);
        "MICROSOFT*XBOX*MEDIA"u8.CopyTo(descriptor);
        "MICROSOFT*XBOX*MEDIA"u8.CopyTo(descriptor[0x7EC..]);
        BinaryPrimitives.WriteUInt32LittleEndian(descriptor[0x14..], 33);
        BinaryPrimitives.WriteUInt32LittleEndian(descriptor[0x18..], Sector);

        // The root table has one entry: default.xbe in sector 34
        var entry = image.AsSpan(33 * Sector);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[4..], 34);
        BinaryPrimitives.WriteUInt32LittleEndian(entry[8..], 2 * Sector);
        entry[13] = (byte)"default.xbe".Length;
        "default.xbe"u8.CopyTo(entry[14..]);

        // default.xbe: the header points at the certificate 0x200 bytes in
        var xbe = image.AsSpan(34 * Sector);
        "XBEH"u8.CopyTo(xbe);
        BinaryPrimitives.WriteUInt32LittleEndian(xbe[0x104..], 0x10000);
        BinaryPrimitives.WriteUInt32LittleEndian(xbe[0x118..], 0x10200);

        var certificate = xbe[0x200..];
        BinaryPrimitives.WriteUInt32LittleEndian(certificate[0x08..], titleId);
        Encoding.Unicode.GetBytes(title).CopyTo(certificate[0x0C..]);
        BinaryPrimitives.WriteUInt32LittleEndian(certificate[0xA0..], 1);

        File.WriteAllBytes(path, image);
    }
}
