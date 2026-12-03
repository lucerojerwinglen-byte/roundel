using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// A slice badge shows the window count on a normal slice, or the app count on the More slice.
public class SliceBadgeTests
{
    [Fact]
    public void Slice_with_one_window_shows_no_badge()
    {
        Assert.Equal("", SliceBadge.Text(count: 1, isMore: false));
    }

    [Fact]
    public void Slice_with_three_windows_shows_3()
    {
        Assert.Equal("3", SliceBadge.Text(count: 3, isMore: false));
    }

    [Theory]
    [InlineData(5, "5")]
    [InlineData(2, "2")]
    public void More_slice_always_shows_its_app_count(int apps, string expected)
    {
        Assert.Equal(expected, SliceBadge.Text(count: apps, isMore: true));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    public void Zero_or_negative_count_shows_no_badge(int count, bool isMore)
    {
        Assert.Equal("", SliceBadge.Text(count, isMore));
    }
}
