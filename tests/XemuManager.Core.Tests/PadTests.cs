using XemuManager.Core.Input;

namespace XemuManager.Core.Tests;

public class PadTests
{
    private static PadSnapshot Pressed(params PadButton[] buttons) =>
        new(buttons.Aggregate(0, (sum, b) => sum | PadSnapshot.Bit(b)), 0, 0);

    [Fact]
    public void A_button_gives_one_press_however_long_it_is_held()
    {
        var repeater = new PadRepeater();
        var start = DateTime.UtcNow;

        Assert.Equal([PadButton.South], repeater.Update(Pressed(PadButton.South), start));
        Assert.Empty(repeater.Update(Pressed(PadButton.South), start.AddSeconds(2)));
    }

    [Fact]
    public void A_direction_repeats_after_a_wait_and_faster_after_that()
    {
        var repeater = new PadRepeater();
        var start = DateTime.UtcNow;
        var right = Pressed(PadButton.Right);

        Assert.Single(repeater.Update(right, start));
        Assert.Empty(repeater.Update(right, start + TimeSpan.FromMilliseconds(200)));
        Assert.Single(repeater.Update(right, start + PadRepeater.FirstRepeat));
        Assert.Empty(repeater.Update(right, start + PadRepeater.FirstRepeat + TimeSpan.FromMilliseconds(30)));
        Assert.Single(repeater.Update(right, start + PadRepeater.FirstRepeat + PadRepeater.NextRepeat));
    }

    [Fact]
    public void Releasing_and_pressing_again_is_a_new_press()
    {
        var repeater = new PadRepeater();
        var now = DateTime.UtcNow;

        repeater.Update(Pressed(PadButton.South), now);
        repeater.Update(Pressed(), now.AddMilliseconds(50));
        Assert.Single(repeater.Update(Pressed(PadButton.South), now.AddMilliseconds(100)));
    }

    [Fact]
    public void The_left_stick_works_as_directions()
    {
        var repeater = new PadRepeater();
        var presses = repeater.Update(new PadSnapshot(0, -30000, 0), DateTime.UtcNow);
        Assert.Equal([PadButton.Left], presses);
    }

    [Theory]
    [InlineData(PadKind.Xbox, PadButton.South, "A")]
    [InlineData(PadKind.PlayStation, PadButton.South, "✕")]
    [InlineData(PadKind.Switch, PadButton.South, "B")]
    [InlineData(PadKind.Switch, PadButton.East, "A")]
    [InlineData(PadKind.None, PadButton.North, "Y")]
    public void Glyphs_follow_the_pad_that_is_plugged_in(PadKind kind, PadButton button, string label)
    {
        Assert.Equal(label, PadGlyphs.Label(kind, button));
    }
}
