using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// Pins: ADR 0002 (pin file / pin logic). A PinBoard maps slice index -> app key (exe path).
public class PinBoardTests
{
    private const string Spotify = "C:\\apps\\spotify.exe";
    private const string Chrome = "C:\\apps\\chrome.exe";

    [Fact]
    public void Empty_board_has_no_pins()
    {
        Assert.Empty(PinBoard.Empty.Pins);
    }

    [Fact]
    public void TryPin_on_a_free_slice_pins_the_app()
    {
        var board = new PinBoard(new Dictionary<int, string>());

        Assert.True(board.TryPin(3, Spotify));
        Assert.Equal(Spotify, board.Pins[3]);
    }

    [Fact]
    public void TryPin_on_the_More_slice_is_refused_and_pins_are_unchanged()
    {
        var board = new PinBoard(new Dictionary<int, string> { [1] = Chrome });

        Assert.False(board.TryPin(PinBoard.UnpinnableSlice, Spotify));
        Assert.Equal(new Dictionary<int, string> { [1] = Chrome }, board.Pins);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(8)]
    [InlineData(100)]
    public void TryPin_out_of_range_is_refused_and_pins_are_unchanged(int slice)
    {
        var board = new PinBoard(new Dictionary<int, string> { [1] = Chrome });

        Assert.False(board.TryPin(slice, Spotify));
        Assert.Equal(new Dictionary<int, string> { [1] = Chrome }, board.Pins);
    }

    [Fact]
    public void TryPin_the_same_app_on_another_slice_moves_it()
    {
        var board = new PinBoard(new Dictionary<int, string> { [2] = Spotify });

        Assert.True(board.TryPin(5, Spotify));

        Assert.Equal(new Dictionary<int, string> { [5] = Spotify }, board.Pins);
    }

    [Fact]
    public void TryPin_the_same_app_with_different_letter_case_still_moves_it()
    {
        var board = new PinBoard(new Dictionary<int, string> { [2] = Spotify });

        Assert.True(board.TryPin(5, Spotify.ToUpperInvariant()));

        Assert.Single(board.Pins);
        Assert.True(board.Pins.ContainsKey(5));
    }

    [Fact]
    public void TryPin_replaces_whatever_was_on_that_slice()
    {
        var board = new PinBoard(new Dictionary<int, string> { [2] = Chrome });

        Assert.True(board.TryPin(2, Spotify));

        Assert.Equal(new Dictionary<int, string> { [2] = Spotify }, board.Pins);
    }

    [Fact]
    public void Unpin_removes_the_pin()
    {
        var board = new PinBoard(new Dictionary<int, string> { [2] = Chrome, [4] = Spotify });

        board.Unpin(2);

        Assert.Equal(new Dictionary<int, string> { [4] = Spotify }, board.Pins);
    }

    [Fact]
    public void Unpin_a_slice_that_is_not_pinned_does_nothing()
    {
        var board = new PinBoard(new Dictionary<int, string> { [4] = Spotify });

        board.Unpin(0);

        Assert.Equal(new Dictionary<int, string> { [4] = Spotify }, board.Pins);
    }

    [Fact]
    public void Json_round_trip_keeps_the_same_pins()
    {
        var board = new PinBoard(new Dictionary<int, string> { [0] = Chrome, [3] = Spotify });

        var back = PinBoard.FromJson(board.ToJson());

        Assert.Equal(board.Pins.OrderBy(p => p.Key), back.Pins.OrderBy(p => p.Key));
    }

    [Fact]
    public void Json_round_trip_of_an_empty_board_is_empty()
    {
        var back = PinBoard.FromJson(PinBoard.Empty.ToJson());

        Assert.Empty(back.Pins);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("[[[")]
    public void FromJson_broken_text_throws_instead_of_returning_silently(string broken)
    {
        var ex = Record.Exception(() => PinBoard.FromJson(broken));

        Assert.True(
            ex is FormatException or System.Text.Json.JsonException,
            $"Expected FormatException or JsonException, got: {ex?.GetType().Name ?? "none"}");
    }
}
