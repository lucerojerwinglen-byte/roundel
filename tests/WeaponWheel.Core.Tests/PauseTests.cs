using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class PauseTests
{
    private static AltTabGesture OpenWheel()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        g.Tick(atMs: 1150);
        return g;
    }

    [Fact]
    public void While_paused_a_full_alt_tab_hold_does_nothing_and_never_opens()
    {
        var g = new AltTabGesture();
        g.Pause();
        Assert.True(g.IsPaused);

        g.AltDown();
        Assert.Equal(GestureCommand.None, g.Tab(atMs: 1000, shift: false));
        Assert.Equal(GestureCommand.None, g.Tick(atMs: 1200));
        Assert.False(g.IsWheelOpen);
        Assert.False(g.IsActive);
        Assert.Equal(GestureCommand.None, g.AltUp(atMs: 1250));
    }

    [Fact]
    public void While_paused_every_other_input_returns_none()
    {
        var g = new AltTabGesture();
        g.Pause();
        Assert.Equal(GestureCommand.None, g.Cycle(next: true));
        Assert.Equal(GestureCommand.None, g.Escape());
        Assert.Equal(GestureCommand.None, g.RightClick());
        Assert.Equal(GestureCommand.None, g.CloseKey());
        Assert.False(g.IsActive);
    }

    [Fact]
    public void Pausing_while_the_wheel_is_open_closes_it()
    {
        var g = OpenWheel();
        g.Pause();
        Assert.False(g.IsWheelOpen);
        Assert.False(g.IsActive);
        Assert.Equal(GestureCommand.None, g.AltUp(atMs: 2000));
    }

    [Fact]
    public void After_resume_the_wheel_opens_again()
    {
        var g = new AltTabGesture();
        g.Pause();
        g.Resume();
        Assert.False(g.IsPaused);

        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.OpenWheel, g.Tick(atMs: 1150));
        Assert.True(g.IsWheelOpen);
    }

    [Fact]
    public void After_resume_a_quick_tap_jumps_to_last_window()
    {
        var g = new AltTabGesture();
        g.Pause();
        g.Resume();

        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.JumpToLast, g.AltUp(atMs: 1050));
    }
}
