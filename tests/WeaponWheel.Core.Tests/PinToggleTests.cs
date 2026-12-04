using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class PinToggleTests
{
    private static Slice<string> One(string app) => new(new[] { app }, false);
    private static Slice<string> Empty() => new(Array.Empty<string>(), false);

    private static IReadOnlyList<Slice<string>> Wheel() => new[]
    {
        One("a.exe"), One("b.exe"), One("c.exe"), One("d.exe"),
        Empty(), Empty(), Empty(), Empty(),
    };

    private static string? Key(string app) => app;

    private static AltTabGesture OpenWheel()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        g.Tick(atMs: 1150);
        return g;
    }

    [Fact]
    public void Right_click_on_an_unpinned_app_slice_pins_it_to_that_slice()
    {
        var pins = PinBoard.Empty;
        Assert.True(PinToggle.Apply(pins, Wheel(), 3, Key));
        Assert.Equal("d.exe", pins.Pins[3]);
    }

    [Fact]
    public void Right_click_again_on_a_pinned_slice_unpins_it()
    {
        var pins = PinBoard.Empty;
        PinToggle.Apply(pins, Wheel(), 3, Key);
        Assert.True(PinToggle.Apply(pins, Wheel(), 3, Key));
        Assert.False(pins.Pins.ContainsKey(3));
    }

    [Fact]
    public void Right_click_on_a_faded_pin_slice_unpins_it()
    {
        var pins = new PinBoard(new Dictionary<int, string> { [5] = "gone.exe" });
        var slices = Wheel().ToList();
        slices[5] = new Slice<string>(Array.Empty<string>(), false, "gone.exe");
        Assert.True(PinToggle.Apply(pins, slices, 5, Key));
        Assert.False(pins.Pins.ContainsKey(5));
    }

    [Fact]
    public void Right_click_on_the_More_slice_does_nothing()
    {
        var pins = PinBoard.Empty;
        var slices = Wheel().ToList();
        slices[7] = new Slice<string>(new[] { "x.exe", "y.exe" }, true);
        Assert.False(PinToggle.Apply(pins, slices, 7, Key));
        Assert.Empty(pins.Pins);
    }

    [Fact]
    public void Right_click_on_an_empty_unpinned_slice_does_nothing()
    {
        var pins = PinBoard.Empty;
        Assert.False(PinToggle.Apply(pins, Wheel(), 5, Key));
        Assert.Empty(pins.Pins);
    }

    [Fact]
    public void Right_click_on_an_app_with_no_key_does_nothing()
    {
        var pins = PinBoard.Empty;
        Assert.False(PinToggle.Apply(pins, Wheel(), 0, _ => null));
        Assert.Empty(pins.Pins);
    }

    [Fact]
    public void Right_click_while_the_wheel_is_open_asks_to_toggle_a_pin()
    {
        Assert.Equal(GestureCommand.TogglePin, OpenWheel().RightClick());
    }

    [Fact]
    public void Right_click_when_idle_does_nothing()
    {
        Assert.Equal(GestureCommand.None, new AltTabGesture().RightClick());
    }

    [Fact]
    public void Right_click_while_the_open_is_still_pending_does_nothing()
    {
        var g = new AltTabGesture();
        g.AltDown();
        g.Tab(atMs: 1000, shift: false);
        Assert.Equal(GestureCommand.None, g.RightClick());
    }
}
