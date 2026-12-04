using System.Text.Json;
using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

// FromJson must refuse what TryPin refuses (ADR 0002).
public class PinBoardValidationTests
{
    [Theory]
    [InlineData("{\"7\":\"C:\\\\a.exe\"}")]                         // More slice
    [InlineData("{\"9\":\"C:\\\\a.exe\"}")]                         // out of range
    [InlineData("{\"-1\":\"C:\\\\a.exe\"}")]                        // out of range
    [InlineData("{\"1\":null}")]                                    // null path
    [InlineData("{\"1\":\"  \"}")]                                  // blank path
    [InlineData("{\"1\":\"C:\\\\a.exe\",\"2\":\"c:\\\\A.EXE\"}")]   // same app twice, any case
    public void FromJson_rejects_pins_that_TryPin_would_refuse(string json)
    {
        Assert.Throws<JsonException>(() => PinBoard.FromJson(json));
    }

    [Fact]
    public void FromJson_still_loads_a_valid_file()
    {
        var board = PinBoard.FromJson("{\"0\":\"C:\\\\a.exe\",\"3\":\"C:\\\\b.exe\"}");

        Assert.Equal("C:\\a.exe", board.Pins[0]);
        Assert.Equal("C:\\b.exe", board.Pins[3]);
        Assert.Equal(2, board.Pins.Count);
    }

    [Fact]
    public void Arrange_places_each_app_key_exactly_once_overall()
    {
        var apps = Enumerable.Range(1, 12).Select(i => $"app{i}").ToArray();
        var pins = PinBoard.Empty;
        pins.TryPin(2, "app9");
        pins.TryPin(5, "app1");

        var slices = SliceLayout.Arrange(apps, a => a, pins);

        var all = slices.SelectMany(s => s.Apps).ToList();
        Assert.Equal(apps.OrderBy(a => a), all.OrderBy(a => a));
    }
}
