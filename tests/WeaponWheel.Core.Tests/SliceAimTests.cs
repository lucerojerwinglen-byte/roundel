using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Slice 0 is at the top, then clockwise. Screen Y grows downward.
public class SliceAimTests
{
    [Fact]
    public void Mouse_moved_40px_up_picks_top_slice()
    {
        Assert.Equal(0, SliceAim.Pick(dx: 0, dy: -40, current: 5));
    }

    [Fact]
    public void Mouse_moved_right_and_down_picks_bottom_right_slice()
    {
        Assert.Equal(3, SliceAim.Pick(dx: 30, dy: 30, current: 0));
    }

    [Fact]
    public void Mouse_moved_left_picks_left_slice()
    {
        Assert.Equal(6, SliceAim.Pick(dx: -40, dy: 0, current: 0));
    }

    [Fact]
    public void Small_wobble_inside_dead_zone_keeps_current_slice()
    {
        Assert.Equal(4, SliceAim.Pick(dx: 3, dy: -2, current: 4));
    }

    [Fact]
    public void No_selection_yet_and_no_movement_stays_unselected()
    {
        Assert.Equal(-1, SliceAim.Pick(dx: 0, dy: 0, current: -1));
    }
}
