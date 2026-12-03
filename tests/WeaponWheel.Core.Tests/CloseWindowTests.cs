using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class CloseWindowTests
{
    private static AltTabGesture OpenWheel()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        g.Tick(atMs: 1150);
        return g;
    }

    // Slice 0 has 3 windows, slice 1 has 2. Starts on slice 0, window 0.
    private static WheelSelection Selection() => new(new[] { 3, 2 }, startSlice: 0);

    [Fact]
    public void Closing_the_middle_window_keeps_the_index_so_the_next_window_is_selected()
    {
        var s = Selection();
        s.NextWindow(); // window index 1 (2 of 3)
        s.WindowClosed();
        Assert.Equal(1, s.Window);
        Assert.False(s.IsSliceEmpty);
    }

    [Fact]
    public void After_closing_a_window_Q_and_E_wrap_over_the_new_count()
    {
        var s = Selection();
        s.NextWindow();
        s.WindowClosed(); // 2 windows left, index 1
        s.NextWindow();
        Assert.Equal(0, s.Window);
        s.PreviousWindow();
        Assert.Equal(1, s.Window);
    }

    [Fact]
    public void Closing_the_last_window_in_the_slice_wraps_selection_to_the_first()
    {
        var s = Selection();
        s.NextWindow();
        s.NextWindow(); // index 2 (3 of 3)
        s.WindowClosed();
        Assert.Equal(0, s.Window);
    }

    [Fact]
    public void Closing_the_only_window_leaves_the_slice_empty()
    {
        var s = new WheelSelection(new[] { 1 }, startSlice: 0);
        s.WindowClosed();
        Assert.True(s.IsSliceEmpty);
        Assert.Equal(0, s.Window);
    }

    [Fact]
    public void Closing_a_window_does_not_change_other_slices_window_counts()
    {
        var s = Selection();
        s.WindowClosed(); // slice 0: 3 -> 2
        s.SelectSlice(1);
        Assert.False(s.IsSliceEmpty);
        s.NextWindow();
        Assert.Equal(1, s.Window);
        s.NextWindow();
        Assert.Equal(0, s.Window); // still wraps over 2
    }

    [Fact]
    public void Close_key_while_the_wheel_is_open_asks_to_close_the_window()
    {
        Assert.Equal(GestureCommand.CloseWindow, OpenWheel().CloseKey());
    }

    [Fact]
    public void Close_key_when_idle_does_nothing()
    {
        Assert.Equal(GestureCommand.None, new AltTabGesture().CloseKey());
    }

    [Fact]
    public void Close_key_while_the_open_is_still_pending_does_nothing()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.None, g.CloseKey());
    }
}
