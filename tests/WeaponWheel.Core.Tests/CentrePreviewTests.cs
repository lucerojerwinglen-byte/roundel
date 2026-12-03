using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Centre preview: thumbnail fitting and the "‹ 2 / 3 ›" window position text.
// Fit coordinates are relative to the box's top-left. Screen Y grows downward.
public class CentrePreviewTests
{
    private const double Tolerance = 0.01;

    [Fact]
    public void Wide_16_9_thumbnail_fits_150x94_box_letterboxed_and_centred()
    {
        var r = ThumbnailFit.Fit(1920, 1080, 150, 94);

        Assert.Equal(0, r.X, Tolerance);
        Assert.Equal(4.8125, r.Y, Tolerance);
        Assert.Equal(150, r.Width, Tolerance);
        Assert.Equal(84.375, r.Height, Tolerance);
    }

    [Fact]
    public void Tall_thumbnail_fits_150x94_box_pillarboxed_and_centred()
    {
        var r = ThumbnailFit.Fit(800, 1200, 150, 94);

        Assert.Equal(43.67, r.X, Tolerance);
        Assert.Equal(0, r.Y, Tolerance);
        Assert.Equal(62.67, r.Width, Tolerance);
        Assert.Equal(94, r.Height, Tolerance);
    }

    [Fact]
    public void Zero_size_thumbnail_gives_empty_rect_without_throwing()
    {
        Assert.Equal((0.0, 0.0, 0.0, 0.0), ThumbnailFit.Fit(0, 0, 150, 94));
    }

    [Fact]
    public void Zero_width_thumbnail_gives_empty_rect_without_throwing()
    {
        Assert.Equal((0.0, 0.0, 0.0, 0.0), ThumbnailFit.Fit(0, 1080, 150, 94));
    }

    [Fact]
    public void Second_of_three_windows_shows_2_of_3_between_chevrons()
    {
        Assert.Equal("‹ 2 / 3 ›", WindowPosition.Text(1, 3));
    }

    [Fact]
    public void Single_window_shows_no_position_text()
    {
        Assert.Equal("", WindowPosition.Text(0, 1));
    }

    [Fact]
    public void Zero_windows_shows_no_position_text()
    {
        Assert.Equal("", WindowPosition.Text(0, 0));
    }
}
