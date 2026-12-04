using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Pins on the wheel: ADR 0002. Apps are plain strings; the string is its own key (exe path).
public class SliceLayoutPinTests
{
    private const string Spotify = "C:\\apps\\spotify.exe";
    private const string Chrome = "C:\\apps\\chrome.exe";

    private static PinBoard Pins(params (int Slice, string Key)[] pins) =>
        new(pins.ToDictionary(p => p.Slice, p => p.Key));

    private static IReadOnlyList<Slice<string>> Arrange(string[] apps, PinBoard pins) =>
        SliceLayout.Arrange(apps, a => a, pins);

    private static string[] Apps(int count) =>
        Enumerable.Range(1, count).Select(i => $"C:\\apps\\app{i}.exe").ToArray();

    [Fact]
    public void Arrange_always_returns_eight_slices()
    {
        Assert.Equal(8, Arrange(Array.Empty<string>(), PinBoard.Empty).Count);
        Assert.Equal(8, Arrange(Apps(3), Pins((2, Spotify))).Count);
        Assert.Equal(8, Arrange(Apps(20), PinBoard.Empty).Count);
    }

    [Fact]
    public void Pinned_app_stays_on_its_slice_when_it_is_the_most_recent()
    {
        var slices = Arrange(new[] { Spotify, "a", "b", "c", "d" }, Pins((3, Spotify)));

        Assert.Equal(new[] { Spotify }, slices[3].Apps);
    }

    [Fact]
    public void Pinned_app_stays_on_its_slice_when_it_is_the_least_recent()
    {
        var slices = Arrange(new[] { "a", "b", "c", "d", Spotify }, Pins((3, Spotify)));

        Assert.Equal(new[] { Spotify }, slices[3].Apps);
    }

    [Fact]
    public void Pinned_app_is_not_listed_on_any_other_slice()
    {
        var slices = Arrange(new[] { "a", "b", Spotify }, Pins((3, Spotify)));

        Assert.Equal(1, slices.SelectMany(s => s.Apps).Count(a => a == Spotify));
    }

    [Fact]
    public void Pinned_but_closed_app_leaves_an_empty_faded_slice()
    {
        var slices = Arrange(new[] { "a", "b", "c", "d", "e" }, Pins((2, Spotify)));

        Assert.Empty(slices[2].Apps);
        Assert.Equal(Spotify, slices[2].FadedPinKey);
        Assert.False(slices[2].IsMore);
    }

    [Fact]
    public void Pinned_but_closed_slice_is_not_filled_by_other_apps()
    {
        var slices = Arrange(new[] { "a", "b", "c" }, Pins((0, Spotify)));

        Assert.Empty(slices[0].Apps);
        Assert.Equal(new[] { "a" }, slices[1].Apps);
        Assert.Equal(new[] { "b" }, slices[2].Apps);
        Assert.Equal(new[] { "c" }, slices[3].Apps);
    }

    [Fact]
    public void Unpinned_apps_fill_free_slices_in_recent_order_skipping_pinned_slices()
    {
        var slices = Arrange(new[] { "a", "b", Spotify, "c" }, Pins((0, Spotify), (2, Chrome)));

        Assert.Equal(new[] { Spotify }, slices[0].Apps);
        Assert.Equal(new[] { "a" }, slices[1].Apps);
        Assert.Equal(Chrome, slices[2].FadedPinKey);
        Assert.Equal(new[] { "b" }, slices[3].Apps);
        Assert.Equal(new[] { "c" }, slices[4].Apps);
    }

    [Fact]
    public void Free_slices_with_nothing_to_fill_are_empty_and_not_faded()
    {
        var slices = Arrange(new[] { "a" }, Pins((3, Spotify)));

        foreach (var i in new[] { 1, 2, 4, 5, 6, 7 })
        {
            Assert.Empty(slices[i].Apps);
            Assert.Null(slices[i].FadedPinKey);
            Assert.False(slices[i].IsMore);
        }
    }

    [Fact]
    public void More_still_holds_the_overflow_when_there_are_pins()
    {
        // 2 pins (slices 1 and 4, both running) + 10 unpinned. Free slices before 7: 0,2,3,5,6 get one each.
        var unpinned = Apps(10);
        var recent = unpinned.Take(3).Append(Spotify).Concat(unpinned.Skip(3)).Append(Chrome).ToArray();

        var slices = Arrange(recent, Pins((1, Spotify), (4, Chrome)));

        Assert.Equal(new[] { Spotify }, slices[1].Apps);
        Assert.Equal(new[] { Chrome }, slices[4].Apps);
        Assert.Equal(new[] { unpinned[0] }, slices[0].Apps);
        Assert.Equal(new[] { unpinned[1] }, slices[2].Apps);
        Assert.Equal(new[] { unpinned[2] }, slices[3].Apps);
        Assert.Equal(new[] { unpinned[3] }, slices[5].Apps);
        Assert.Equal(new[] { unpinned[4] }, slices[6].Apps);
        Assert.True(slices[7].IsMore);
        Assert.Equal(unpinned.Skip(5).ToArray(), slices[7].Apps);
    }

    [Fact]
    public void Slice_seven_is_not_More_when_the_unpinned_apps_fit_in_the_free_slices()
    {
        var slices = Arrange(Apps(7), Pins((2, Spotify)));

        Assert.False(slices[7].IsMore);
    }

    [Fact]
    public void Pinned_key_matches_case_insensitively()
    {
        var slices = Arrange(new[] { "a", Spotify.ToUpperInvariant() }, Pins((3, Spotify)));

        Assert.Equal(new[] { Spotify.ToUpperInvariant() }, slices[3].Apps);
        Assert.Null(slices[3].FadedPinKey);
    }

    [Fact]
    public void Apps_with_a_null_key_are_never_treated_as_pinned()
    {
        var slices = SliceLayout.Arrange(
            new[] { "nokey", "a" },
            app => app == "nokey" ? null : app,
            Pins((0, Spotify)));

        Assert.Equal(Spotify, slices[0].FadedPinKey);
        Assert.Equal(new[] { "nokey" }, slices[1].Apps);
        Assert.Equal(new[] { "a" }, slices[2].Apps);
    }
}
