using WeaponWheel.Core;

namespace WeaponWheel.Core.Tests;

public class SliceWindowsTests
{
    private static readonly Dictionary<string, IReadOnlyList<string>> Windows = new()
    {
        ["Chrome"] = new[] { "Chrome 1", "Chrome 2" },
        ["Excel"] = new[] { "Excel 1" },
    };

    private static IReadOnlyList<string> WindowsOf(string app) => Windows[app];

    private static IReadOnlyList<string> MoreSlice() =>
        SliceWindows.Flatten(new[] { "Chrome", "Excel" }, WindowsOf);

    [Fact]
    public void Flatten_the_More_slice_lists_app_order_then_window_order()
    {
        Assert.Equal(new[] { "Chrome 1", "Chrome 2", "Excel 1" }, MoreSlice());
    }

    [Fact]
    public void Flatten_one_app_gives_its_windows()
    {
        Assert.Equal(new[] { "Excel 1" }, SliceWindows.Flatten(new[] { "Excel" }, WindowsOf));
    }

    [Fact]
    public void Flatten_no_apps_gives_no_windows()
    {
        Assert.Empty(SliceWindows.Flatten(Array.Empty<string>(), WindowsOf));
    }

    [Fact]
    public void Target_is_the_first_window_of_the_start_slice()
    {
        var perSlice = new IReadOnlyList<string>[] { new[] { "VS Code 1" }, new[] { "Chrome 1", "Chrome 2", "Chrome 3" } };
        var selection = new WheelSelection(new[] { 1, 3 }, startSlice: 1);

        Assert.Equal("Chrome 1", SliceWindows.Target(perSlice, selection));
    }

    [Fact]
    public void Target_after_NextWindow_twice_is_the_shown_window()
    {
        var perSlice = new IReadOnlyList<string>[] { new[] { "VS Code 1" }, new[] { "Chrome 1", "Chrome 2", "Chrome 3" } };
        var selection = new WheelSelection(new[] { 1, 3 }, startSlice: 1);
        selection.NextWindow();
        selection.NextWindow();

        Assert.Equal("Chrome 3", SliceWindows.Target(perSlice, selection));
    }

    [Fact]
    public void Target_on_the_More_slice_reaches_a_window_of_the_second_app()
    {
        var more = MoreSlice();
        var perSlice = new IReadOnlyList<string>[] { more };
        var selection = new WheelSelection(new[] { more.Count }, startSlice: 0);
        selection.NextWindow();
        selection.NextWindow();

        Assert.Equal("Excel 1", SliceWindows.Target(perSlice, selection));
    }

    [Fact]
    public void Target_after_SelectSlice_is_that_slices_first_window()
    {
        var perSlice = new IReadOnlyList<string>[] { new[] { "VS Code 1" }, new[] { "Chrome 1", "Chrome 2", "Chrome 3" } };
        var selection = new WheelSelection(new[] { 1, 3 }, startSlice: 0);
        selection.SelectSlice(1);

        Assert.Equal("Chrome 1", SliceWindows.Target(perSlice, selection));
    }

    [Fact]
    public void Target_with_a_slice_beyond_the_lists_throws()
    {
        var perSlice = new IReadOnlyList<string>[] { new[] { "VS Code 1" } };
        var selection = new WheelSelection(new[] { 1, 1 }, startSlice: 1);

        var ex = Record.Exception(() => SliceWindows.Target(perSlice, selection));

        Assert.True(
            ex is ArgumentOutOfRangeException or IndexOutOfRangeException,
            $"Expected an out-of-range exception, got: {ex?.GetType().Name ?? "none"}");
    }

    // ADR 0002: releasing Alt on an empty or faded-pin slice does nothing.
    [Fact]
    public void TryTarget_on_an_empty_slice_is_false_and_gives_no_window()
    {
        var perSlice = new IReadOnlyList<string>[] { new[] { "VS Code 1" }, Array.Empty<string>() };
        var selection = new WheelSelection(new[] { 1, 0 }, startSlice: 1);

        Assert.False(SliceWindows.TryTarget(perSlice, selection, out var target));
        Assert.Null(target);
    }

    [Fact]
    public void TryTarget_on_a_slice_with_windows_is_true_with_the_shown_window()
    {
        var perSlice = new IReadOnlyList<string>[] { Array.Empty<string>(), new[] { "Chrome 1", "Chrome 2" } };
        var selection = new WheelSelection(new[] { 0, 2 }, startSlice: 1);
        selection.NextWindow();

        Assert.True(SliceWindows.TryTarget(perSlice, selection, out var target));
        Assert.Equal("Chrome 2", target);
    }

    [Fact]
    public void ScrollWheel_down_is_next()
    {
        Assert.True(ScrollWheel.IsNext(0xFF880000)); // delta -120
    }

    [Fact]
    public void ScrollWheel_up_is_not_next()
    {
        Assert.False(ScrollWheel.IsNext(0x00780000)); // delta +120
    }
}
