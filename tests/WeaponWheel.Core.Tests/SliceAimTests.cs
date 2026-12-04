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

    // PickOnWheel (#35): the cursor's offset from the wheel's centre. Only the ring of slices counts (between hub and rim);
    // anywhere else the selection stays as it is. Radii here are the real ones: hub 149, rim 262.
    private const double Hub = 149, Rim = 262;

    [Theory]
    [InlineData(0, -200, 0)]    // straight up
    [InlineData(200, 0, 2)]     // right
    [InlineData(0, 200, 4)]     // down
    [InlineData(-200, 0, 6)]    // left
    [InlineData(-140, -140, 7)] // up-left
    public void On_the_ring_the_cursor_picks_the_slice_it_is_over(double dx, double dy, int expected)
    {
        Assert.Equal(expected, SliceAim.PickOnWheel(dx, dy, current: 5, Hub, Rim));
    }

    [Fact]
    public void Over_the_hub_the_selection_stays()
    {
        Assert.Equal(5, SliceAim.PickOnWheel(0, -100, current: 5, Hub, Rim));
        Assert.Equal(5, SliceAim.PickOnWheel(0, 0, current: 5, Hub, Rim));
    }

    [Fact]
    public void Outside_the_circle_the_selection_stays()
    {
        Assert.Equal(5, SliceAim.PickOnWheel(0, -300, current: 5, Hub, Rim));
        Assert.Equal(5, SliceAim.PickOnWheel(900, 700, current: 5, Hub, Rim));
    }

    [Fact]
    public void The_hub_edge_and_the_rim_edge_count_as_inside()
    {
        Assert.Equal(0, SliceAim.PickOnWheel(0, -Hub, current: 5, Hub, Rim));
        Assert.Equal(0, SliceAim.PickOnWheel(0, -Rim, current: 5, Hub, Rim));
        Assert.Equal(5, SliceAim.PickOnWheel(0, -(Rim + 0.5), current: 5, Hub, Rim));
    }

    [Fact]
    public void A_small_move_on_the_ring_still_picks_there_is_no_dead_zone_on_the_ring()
    {
        // Hovering a slice selects it at once; the 25 px dead zone only existed for aiming from the open point.
        Assert.Equal(2, SliceAim.PickOnWheel(150, 1, current: 0, Hub, Rim));
    }
}
