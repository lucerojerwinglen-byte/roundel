using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class WheelSelectionTests
{
    // Slice 0 = Chrome with 3 windows, slice 1 = 1 window, slice 2 = 2 windows.
    private static WheelSelection Chrome() => new(new[] { 3, 1, 2 }, startSlice: 0);

    [Fact]
    public void Starts_on_the_start_slice_at_window_zero()
    {
        var s = Chrome();
        Assert.Equal(0, s.Slice);
        Assert.Equal(0, s.Window);
    }

    [Fact]
    public void NextWindow_twice_selects_window_two()
    {
        var s = Chrome();
        s.NextWindow();
        s.NextWindow();
        Assert.Equal(2, s.Window);
    }

    [Fact]
    public void NextWindow_past_the_last_window_wraps_to_zero()
    {
        var s = Chrome();
        s.NextWindow();
        s.NextWindow();
        s.NextWindow();
        Assert.Equal(0, s.Window);
    }

    [Fact]
    public void PreviousWindow_from_zero_wraps_to_the_last_window()
    {
        var s = Chrome();
        s.PreviousWindow();
        Assert.Equal(2, s.Window);
    }

    [Fact]
    public void SelectSlice_to_a_different_slice_resets_window_to_zero()
    {
        var s = Chrome();
        s.NextWindow();
        s.SelectSlice(2);
        Assert.Equal(2, s.Slice);
        Assert.Equal(0, s.Window);
    }

    [Fact]
    public void SelectSlice_to_the_same_slice_keeps_the_window()
    {
        var s = Chrome();
        s.NextWindow();
        s.SelectSlice(0);
        Assert.Equal(1, s.Window);
    }

    [Fact]
    public void Slice_with_one_window_keeps_window_at_zero_for_next_and_previous()
    {
        var s = Chrome();
        s.SelectSlice(1);
        s.NextWindow();
        Assert.Equal(0, s.Window);
        s.PreviousWindow();
        Assert.Equal(0, s.Window);
    }
}
