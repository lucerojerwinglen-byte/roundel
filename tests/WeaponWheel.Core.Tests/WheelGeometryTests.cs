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
}
