using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Start selection = the previous app (ADR 0003): found wherever pins put it; stepping skips empty slices.
public class SliceStepsTests
{
    [Fact]
    public void SliceOf_finds_an_app_on_a_normal_slice()
    {
        var slices = SliceLayout.Arrange(new[] { "a", "b", "c" }, a => a, PinBoard.Empty);

        Assert.Equal(1, SliceLayout.SliceOf(slices, "b"));
    }

    [Fact]
    public void SliceOf_finds_the_previous_app_wherever_pins_put_it()
    {
        var pins = PinBoard.Empty;
        pins.TryPin(3, "spotify");
        var slices = SliceLayout.Arrange(new[] { "spotify", "chrome", "code" }, a => a, pins);

        Assert.Equal(0, SliceLayout.SliceOf(slices, "chrome"));
        Assert.Equal(3, SliceLayout.SliceOf(slices, "spotify"));
    }

    [Fact]
    public void SliceOf_returns_the_More_slice_for_an_app_inside_it()
    {
        var apps = Enumerable.Range(1, 12).Select(i => $"app{i}").ToArray();
        var slices = SliceLayout.Arrange(apps, a => a, PinBoard.Empty);

        Assert.Equal(7, SliceLayout.SliceOf(slices, "app11"));
    }

    [Fact]
    public void SliceOf_returns_minus_one_for_a_missing_app()
    {
        var slices = SliceLayout.Arrange(new[] { "a", "b" }, a => a, PinBoard.Empty);

        Assert.Equal(-1, SliceLayout.SliceOf(slices, "zzz"));
    }

    [Fact]
    public void Step_clockwise_wraps_past_the_last_slice_with_windows()
    {
        Assert.Equal(0, SliceSteps.Step(new[] { 1, 1, 1, 0, 0, 0, 0, 0 }, 2, +1));
    }

    [Fact]
    public void Step_anticlockwise_wraps_before_the_first_slice()
    {
        Assert.Equal(2, SliceSteps.Step(new[] { 1, 1, 1, 0, 0, 0, 0, 0 }, 0, -1));
    }

    [Fact]
    public void Step_skips_empty_slices_in_the_middle()
    {
        Assert.Equal(3, SliceSteps.Step(new[] { 1, 0, 0, 2, 0, 0, 0, 0 }, 0, +1));
    }

    [Fact]
    public void Step_stays_put_when_no_other_slice_has_windows()
    {
        Assert.Equal(0, SliceSteps.Step(new[] { 1, 0, 0, 0, 0, 0, 0, 0 }, 0, +1));
        Assert.Equal(0, SliceSteps.Step(new[] { 1, 0, 0, 0, 0, 0, 0, 0 }, 0, -1));
    }

    [Fact]
    public void Step_skips_a_faded_pin_slice_because_its_count_is_zero()
    {
        // Slice 1 is a faded pin (app not running): count 0.
        Assert.Equal(2, SliceSteps.Step(new[] { 1, 0, 1, 0, 0, 0, 0, 0 }, 0, +1));
    }
}
