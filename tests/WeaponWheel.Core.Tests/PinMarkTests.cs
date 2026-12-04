using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Pin mark and pin message on the wheel (ticket #21, ADR 0002). Apps are plain strings; the string is its own key.
public class PinMarkTests
{
    private const string Spotify = "C:\\apps\\spotify.exe";
    private const string Chrome = "C:\\apps\\chrome.exe";

    private static PinBoard BoardWith(params (int Slice, string Key)[] pins)
    {
        var board = PinBoard.Empty;
        foreach (var (slice, key) in pins)
            Assert.True(board.TryPin(slice, key));
        return board;
    }

    private static IReadOnlyList<Slice<string>> Arrange(string[] apps, PinBoard pins) =>
        SliceLayout.Arrange(apps, a => a, pins);

    private static string[] Apps(int count) =>
        Enumerable.Range(1, count).Select(i => $"C:\\apps\\app{i}.exe").ToArray();

    [Fact]
    public void Shows_is_true_for_a_live_pinned_slice()
    {
        var pins = BoardWith((2, Spotify));
        var slices = Arrange(new[] { "a", "b", Spotify }, pins);

        Assert.Equal(new[] { Spotify }, slices[2].Apps);
        Assert.True(PinMark.Shows(pins, slices, 2));
    }

    [Fact]
    public void Shows_is_true_for_a_faded_pinned_slice()
    {
        var pins = BoardWith((3, Chrome));
        var slices = Arrange(new[] { "a", "b" }, pins);

        Assert.Empty(slices[3].Apps);
        Assert.Equal(Chrome, slices[3].FadedPinKey);
        Assert.True(PinMark.Shows(pins, slices, 3));
    }

    [Fact]
    public void Shows_is_false_for_an_unpinned_slice_holding_an_app()
    {
        var pins = BoardWith((3, Chrome));
        var slices = Arrange(new[] { "a", "b" }, pins);

        Assert.NotEmpty(slices[0].Apps);
        Assert.False(PinMark.Shows(pins, slices, 0));
        Assert.False(PinMark.Shows(pins, slices, 1));
    }

    [Fact]
    public void Shows_is_false_for_an_empty_slice()
    {
        var pins = BoardWith((3, Chrome));
        var slices = Arrange(new[] { "a" }, pins);

        Assert.Empty(slices[5].Apps);
        Assert.Null(slices[5].FadedPinKey);
        Assert.False(PinMark.Shows(pins, slices, 5));
    }

    [Fact]
    public void Shows_is_false_for_the_More_slice_even_when_pins_exist_elsewhere()
    {
        var pins = BoardWith((2, Spotify));
        var slices = Arrange(Apps(12).Append(Spotify).ToArray(), pins);

        Assert.True(slices[7].IsMore);
        Assert.True(PinMark.Shows(pins, slices, 2));
        Assert.False(PinMark.Shows(pins, slices, 7));
    }

    [Fact]
    public void Shows_is_false_for_an_index_outside_the_wheel_and_does_not_throw()
    {
        var pins = BoardWith((2, Spotify));
        var slices = Arrange(new[] { Spotify }, pins);

        Assert.False(PinMark.Shows(pins, slices, -1));
        Assert.False(PinMark.Shows(pins, slices, slices.Count));
        Assert.False(PinMark.Shows(pins, slices, 99));
    }

    [Fact]
    public void Message_for_pinning_names_the_slot_number_counting_from_one()
    {
        Assert.Equal("PINNED TO SLOT 2", PinMark.Message(true, 1));
        Assert.Equal("PINNED TO SLOT 1", PinMark.Message(true, 0));
    }

    [Fact]
    public void Message_for_unpinning_says_unpinned()
    {
        Assert.Equal("UNPINNED", PinMark.Message(false, 1));
    }
}
