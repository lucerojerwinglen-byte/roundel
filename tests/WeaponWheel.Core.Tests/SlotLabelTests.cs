using Xunit;

namespace WeaponWheel.Core.Tests;

public class SlotLabelTests
{
    private static Slice<string> App(string key) => new(new[] { key }, false);
    private static Slice<string> More(params string[] keys) => new(keys, true);
    private static Slice<string> Faded(string key) => new(Array.Empty<string>(), false, key);
    private static Slice<string> Empty() => new(Array.Empty<string>(), false);

    private static IReadOnlyList<Slice<string>> SevenApps() =>
        new[] { App("a"), App("b"), App("c"), App("d"), App("e"), App("f"), App("g"), Empty() };

    [Fact]
    public void Text_for_third_of_seven_filled_slices_is_3_of_7()
    {
        Assert.Equal("3 / 7", SlotLabel.Text(SevenApps(), 2));
    }

    [Fact]
    public void Text_for_empty_slice_is_just_its_number()
    {
        Assert.Equal("8", SlotLabel.Text(SevenApps(), 7));
    }

    [Fact]
    public void Total_counts_apps_the_More_slice_and_faded_pins_but_not_empty_slices()
    {
        var slices = new[] { App("a"), App("b"), Faded("c"), Empty(), More("x", "y"), Empty(), Empty(), Empty() };
        Assert.Equal(4, SlotLabel.Total(slices));
    }

    [Fact]
    public void CurrentAppSlice_finds_a_normal_slice()
    {
        Assert.Equal(1, SlotLabel.CurrentAppSlice(SevenApps(), a => a, "b"));
    }

    [Fact]
    public void CurrentAppSlice_finds_a_pinned_slice()
    {
        var slices = new[] { App("a"), Empty(), App("pinned"), Empty() };
        Assert.Equal(2, SlotLabel.CurrentAppSlice(slices, a => a, "pinned"));
    }

    [Fact]
    public void CurrentAppSlice_finds_an_app_inside_the_More_slice()
    {
        var slices = new[] { App("a"), App("b"), App("c"), App("d"), App("e"), App("f"), App("g"), More("x", "y", "z") };
        Assert.Equal(7, SlotLabel.CurrentAppSlice(slices, a => a, "y"));
    }

    [Fact]
    public void CurrentAppSlice_ignores_case()
    {
        Assert.Equal(0, SlotLabel.CurrentAppSlice(SevenApps(), a => a, "A"));
    }

    [Fact]
    public void CurrentAppSlice_is_minus_one_for_a_null_key()
    {
        Assert.Equal(-1, SlotLabel.CurrentAppSlice(SevenApps(), a => a, null));
    }

    [Fact]
    public void CurrentAppSlice_is_minus_one_when_the_app_is_not_shown()
    {
        Assert.Equal(-1, SlotLabel.CurrentAppSlice(SevenApps(), a => a, "zzz"));
    }

    [Fact]
    public void CurrentAppSlice_is_minus_one_for_a_faded_pin_only()
    {
        var slices = new[] { App("a"), Faded("gone"), Empty() };
        Assert.Equal(-1, SlotLabel.CurrentAppSlice(slices, a => a, "gone"));
    }
}
