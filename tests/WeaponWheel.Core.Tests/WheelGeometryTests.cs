using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Slice 0 is at the top (-90 degrees), then clockwise. Screen Y grows downward.
public class WheelGeometryTests
{
    [Fact]
    public void Slice_0_is_centred_straight_up()
    {
        Assert.Equal(-90, WheelGeometry.CentreAngle(0), 2);
    }

    [Fact]
    public void Slices_go_clockwise_45_degrees_apart()
    {
        Assert.Equal(-45, WheelGeometry.CentreAngle(1), 2);
        Assert.Equal(0, WheelGeometry.CentreAngle(2), 2);
        Assert.Equal(90, WheelGeometry.CentreAngle(4), 2);
    }

    [Fact]
    public void Wedge_angles_include_the_gap_on_both_sides()
    {
        var (start, end) = WheelGeometry.WedgeAngles(0);

        Assert.Equal(-90 - 22.5 + WheelGeometry.GapDegrees, start, 2);
        Assert.Equal(-90 + 22.5 - WheelGeometry.GapDegrees, end, 2);
    }

    [Fact]
    public void Slice_0_content_sits_196_straight_above_the_centre()
    {
        var (x, y) = WheelGeometry.ContentOffset(0);

        Assert.Equal(0, x, 2);
        Assert.Equal(-196, y, 2);
    }

    [Fact]
    public void Slice_1_content_sits_on_the_top_right_diagonal()
    {
        var (x, y) = WheelGeometry.ContentOffset(1);

        Assert.Equal(138.59, x, 2);
        Assert.Equal(-138.59, y, 2);
    }

    [Fact]
    public void Slice_2_content_sits_196_to_the_right_of_the_centre()
    {
        var (x, y) = WheelGeometry.ContentOffset(2);

        Assert.Equal(196, x, 2);
        Assert.Equal(0, y, 2);
    }

    [Fact]
    public void Slice_4_content_sits_196_straight_below_the_centre()
    {
        var (x, y) = WheelGeometry.ContentOffset(4);

        Assert.Equal(0, x, 2);
        Assert.Equal(196, y, 2);
    }

    [Fact]
    public void Pop_distance_is_10()
    {
        Assert.Equal(10, WheelGeometry.PopDistance);
    }

    [Fact]
    public void Slice_0_pops_out_straight_up()
    {
        var (x, y) = WheelGeometry.PopOffset(0);

        Assert.Equal(0, x, 2);
        Assert.Equal(-10, y, 2);
    }

    [Fact]
    public void Slice_1_pops_out_on_the_top_right_diagonal()
    {
        var (x, y) = WheelGeometry.PopOffset(1);

        Assert.Equal(7.07, x, 2);
        Assert.Equal(-7.07, y, 2);
    }

    [Fact]
    public void Slice_2_pops_out_to_the_right()
    {
        var (x, y) = WheelGeometry.PopOffset(2);

        Assert.Equal(10, x, 2);
        Assert.Equal(0, y, 2);
    }

    [Fact]
    public void Slice_4_pops_out_straight_down()
    {
        var (x, y) = WheelGeometry.PopOffset(4);

        Assert.Equal(0, x, 2);
        Assert.Equal(10, y, 2);
    }

    [Fact]
    public void Every_slice_pops_out_by_exactly_the_pop_distance()
    {
        for (int slice = 0; slice < 8; slice++)
        {
            var (x, y) = WheelGeometry.PopOffset(slice);

            Assert.Equal(WheelGeometry.PopDistance, Math.Sqrt(x * x + y * y), 2);
        }
    }

    [Fact]
    public void Divider_runs_from_165_to_246()
    {
        var (inner, outer) = WheelGeometry.DividerSpan();

        Assert.Equal(165, inner, 2);
        Assert.Equal(246, outer, 2);
    }

    [Fact]
    public void Wheel_has_room_for_the_aimed_slice_pop_out_and_glow()
    {
        double needed = WheelGeometry.OuterRadius + WheelGeometry.PopGrow + WheelGeometry.PopDistance + WheelGeometry.GlowRadius;

        Assert.True(WheelGeometry.Size / 2 >= needed,
            $"Half the wheel size is {WheelGeometry.Size / 2} but the pop-out needs {needed}.");
    }
}
