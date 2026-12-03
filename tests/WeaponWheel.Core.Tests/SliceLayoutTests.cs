using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// ADR 0002: up to 8 apps get one slice each; beyond that, slice 7 becomes "More".
public class SliceLayoutTests
{
    private static List<string> Apps(int count) =>
        Enumerable.Range(1, count).Select(i => $"App{i}").ToList();

    [Fact]
    public void Twelve_apps_give_seven_single_slices_and_a_More_slice_with_the_other_five_in_order()
    {
        var apps = Apps(12);

        var slices = SliceLayout.Arrange(apps);

        Assert.Equal(SliceLayout.SliceCount, slices.Count);
        for (var i = 0; i < 7; i++)
        {
            Assert.False(slices[i].IsMore);
            Assert.Equal(new[] { apps[i] }, slices[i].Apps);
        }
        Assert.True(slices[7].IsMore);
        Assert.Equal(apps.Skip(7), slices[7].Apps);
    }

    [Fact]
    public void Exactly_eight_apps_give_eight_slices_and_none_is_More()
    {
        var apps = Apps(8);

        var slices = SliceLayout.Arrange(apps);

        Assert.Equal(8, slices.Count);
        Assert.All(slices, s => Assert.False(s.IsMore));
        for (var i = 0; i < 8; i++)
            Assert.Equal(new[] { apps[i] }, slices[i].Apps);
    }

    [Fact]
    public void Three_apps_give_three_slices()
    {
        var apps = Apps(3);

        var slices = SliceLayout.Arrange(apps);

        Assert.Equal(3, slices.Count);
        Assert.All(slices, s => Assert.False(s.IsMore));
        Assert.Equal(apps, slices.Select(s => Assert.Single(s.Apps)).ToList());
    }

    [Fact]
    public void No_apps_give_no_slices()
    {
        Assert.Empty(SliceLayout.Arrange(new List<string>()));
    }

    [Fact]
    public void Nine_apps_give_seven_single_slices_and_a_More_slice_with_two_apps()
    {
        var apps = Apps(9);

        var slices = SliceLayout.Arrange(apps);

        Assert.Equal(8, slices.Count);
        Assert.True(slices[7].IsMore);
        Assert.Equal(new[] { "App8", "App9" }, slices[7].Apps);
        Assert.All(slices.Take(7), s => Assert.False(s.IsMore));
    }
}
