using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class AltTabGestureTests
{
    [Fact]
    public void Quick_tap_jumps_to_last_window_without_opening_wheel()
    {
        var g = new AltTabGesture();
        g.AltDown();
        Assert.Equal(GestureCommand.None, g.Tab(atMs: 1000, shift: false));
        Assert.Equal(GestureCommand.None, g.Tick(atMs: 1090));
        Assert.Equal(GestureCommand.JumpToLast, g.AltUp(atMs: 1095));
    }

    [Fact]
    public void Holding_for_100ms_opens_the_wheel()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.OpenWheel, g.Tick(atMs: 1100));
        Assert.True(g.IsWheelOpen);
    }

    [Fact]
    public void The_hold_is_100ms_not_a_hair_less()
    {
        Assert.Equal(100, AltTabGesture.HoldToOpenMs);
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.None, g.Tick(atMs: 1099));
        Assert.False(g.IsWheelOpen);
    }

    [Fact]
    public void Second_tab_before_the_hold_ends_opens_the_wheel_straight_away()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.OpenWheel, g.Tab(atMs: 1050, shift: false));
    }

    [Fact]
    public void Tab_and_shift_tab_step_slices_while_open()
    {
        var g = OpenWheel();
        Assert.Equal(GestureCommand.StepNext, g.Tab(atMs: 2000, shift: false));
        Assert.Equal(GestureCommand.StepPrevious, g.Tab(atMs: 2100, shift: true));
    }

    [Fact]
    public void Releasing_alt_while_open_switches_to_selected()
    {
        var g = OpenWheel();
        Assert.Equal(GestureCommand.SwitchToSelected, g.AltUp(atMs: 3000));
        Assert.False(g.IsWheelOpen);
    }

    [Fact]
    public void Escape_while_open_cancels_and_alt_release_then_does_nothing()
    {
        var g = OpenWheel();
        Assert.Equal(GestureCommand.Cancel, g.Escape());
        Assert.False(g.IsWheelOpen);
        Assert.Equal(GestureCommand.None, g.AltUp(atMs: 3000));
    }

    [Fact]
    public void Alt_alone_does_nothing()
    {
        var g = new AltTabGesture();
        g.AltDown();
        Assert.Equal(GestureCommand.None, g.AltUp(atMs: 500));
    }

    [Fact]
    public void Cycle_does_nothing_when_idle()
    {
        var g = new AltTabGesture();
        Assert.Equal(GestureCommand.None, g.Cycle(next: true));
        Assert.Equal(GestureCommand.None, g.Cycle(next: false));
    }

    [Fact]
    public void Cycle_does_nothing_while_alt_is_held_alone()
    {
        var g = new AltTabGesture();
        g.AltDown();
        Assert.Equal(GestureCommand.None, g.Cycle(next: true));
    }

    [Fact]
    public void Cycle_does_nothing_while_pending()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.None, g.Cycle(next: true));
    }

    [Fact]
    public void Cycle_while_open_returns_CycleNext_or_CyclePrevious()
    {
        var g = OpenWheel();
        Assert.Equal(GestureCommand.CycleNext, g.Cycle(next: true));
        Assert.Equal(GestureCommand.CyclePrevious, g.Cycle(next: false));
    }

    [Fact]
    public void Scroll_while_open_steps_to_the_next_or_previous_app()
    {
        var g = OpenWheel();
        Assert.Equal(GestureCommand.StepNext, g.Scroll(next: true));
        Assert.Equal(GestureCommand.StepPrevious, g.Scroll(next: false));
    }

    [Fact]
    public void Scroll_does_nothing_unless_the_wheel_is_open()
    {
        var idle = new AltTabGesture();
        Assert.Equal(GestureCommand.None, idle.Scroll(next: true));

        var pending = new AltTabGesture();
        pending.AltDown();
        pending.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.None, pending.Scroll(next: true));
    }

    [Fact]
    public void Scroll_does_nothing_while_paused()
    {
        var g = OpenWheel();
        g.Pause();
        Assert.Equal(GestureCommand.None, g.Scroll(next: true));
    }

    private static AltTabGesture OpenWheel()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        g.Tick(atMs: 1200);
        return g;
    }
}
