using XemuManager.Core.LibraryManager;
using XemuManager.Core.Xemu;

namespace XemuManager.Core.Tests;

public class XemuTests
{
    [Fact]
    public void Splits_arguments_and_keeps_quoted_text_together() =>
        Assert.Equal(["-m", "my folder", "-x"], CommandLine.Split("-m \"my folder\"  -x"));

    [Fact]
    public void No_text_means_no_arguments() => Assert.Empty(CommandLine.Split(null));

    [Theory]
    [InlineData(512, true)]
    [InlineData(500, false)]
    public void The_boot_rom_must_be_512_bytes(int size, bool accepted)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, new byte[size]);
            Assert.Equal(accepted, SystemFile.Check(SystemFile.BootRom, path) is null);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_cover_address_comes_from_the_title_id() =>
        Assert.EndsWith("/CC/007/cover_front_thumbnail.jpg", CoverStore.UrlFor("43430007"));

    [Fact]
    public void A_bad_title_id_has_no_cover() => Assert.Null(CoverStore.UrlFor("zzz"));
}
