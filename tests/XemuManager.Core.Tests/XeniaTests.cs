using XemuManager.Core.LibraryManager;
using XemuManager.Core.Xemu;
using Xunit;

namespace XemuManager.Core.Tests;

public class XeniaTests
{
    [Fact]
    public void Settings_become_launch_options()
    {
        var args = new XeniaGameSettings { Gpu = "vulkan", ResolutionScale = 2, Vsync = false, ExtraArguments = "--foo=bar" }.ToArguments();

        Assert.Contains("--gpu=vulkan", args);
        Assert.Contains("--draw_resolution_scale_x=2", args);
        Assert.Contains("--draw_resolution_scale_y=2", args);
        Assert.Contains("--vsync=false", args);
        Assert.Equal("--foo=bar", args[^1]);
        Assert.DoesNotContain(args, a => a.StartsWith("--postprocess_antialiasing"));   // empty means: leave it alone
    }

    [Fact]
    public void Cover_url_uses_the_upper_case_title_id()
    {
        Assert.EndsWith("/titles/4D5307F1/artwork/boxart.jpg", CoverStore.Url360("4d5307f1"));
        Assert.Null(CoverStore.Url360("zzzz"));
    }
}
