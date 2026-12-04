using WeaponWheel.Core;
using Xunit;

namespace WeaponWheel.Core.Tests;

public class LatencyRecorderTests
{
    // 1000 ticks per second, so one tick is one millisecond and the numbers in the tests read as ms.
    private static LatencyRecorder New() => new(ticksPerSecond: 1000);

    [Fact]
    public void Start_then_Stop_records_the_elapsed_milliseconds()
    {
        var r = New();
        r.Start("open", 100);
        r.Stop("open", 250);
        Assert.Equal(150, r.Stats("open")!.MedianMs);
        Assert.Equal(1, r.Stats("open")!.Count);
    }

    [Fact]
    public void Ticks_are_converted_with_the_given_frequency()
    {
        var r = new LatencyRecorder(ticksPerSecond: 10_000_000); // Stopwatch-like: 10 000 ticks = 1 ms
        r.Start("open", 0);
        r.Stop("open", 1_500_000);
        Assert.Equal(150, r.Stats("open")!.MedianMs);
    }

    [Fact]
    public void Stop_without_a_Start_records_nothing()
    {
        var r = New();
        r.Stop("open", 250);
        Assert.Null(r.Stats("open"));
    }

    [Fact]
    public void One_Start_gives_one_sample_a_second_Stop_is_ignored()
    {
        var r = New();
        r.Start("open", 0);
        r.Stop("open", 10);
        r.Stop("open", 500);
        Assert.Equal(1, r.Stats("open")!.Count);
    }

    [Fact]
    public void A_second_Start_replaces_the_first()
    {
        // A quick tap starts "open" but the wheel never shows; the next press must measure from itself.
        var r = New();
        r.Start("open", 0);
        r.Start("open", 1000);
        r.Stop("open", 1180);
        Assert.Equal(180, r.Stats("open")!.MedianMs);
    }

    [Fact]
    public void Measures_are_kept_apart()
    {
        var r = New();
        r.Start("open", 0);
        r.Start("switch", 0);
        r.Stop("switch", 30);
        Assert.Null(r.Stats("open"));
        Assert.Equal(30, r.Stats("switch")!.MedianMs);
    }

    [Fact]
    public void Stats_give_count_min_median_p95_and_max()
    {
        var r = New();
        foreach (var ms in new long[] { 40, 10, 100, 30, 20 })
        {
            r.Start("open", 0);
            r.Stop("open", ms);
        }
        var s = r.Stats("open")!;
        Assert.Equal(5, s.Count);
        Assert.Equal(10, s.MinMs);
        Assert.Equal(30, s.MedianMs);
        Assert.Equal(100, s.P95Ms); // nearest rank: ceil(0.95 * 5) = 5th of 5
        Assert.Equal(100, s.MaxMs);
    }

    [Fact]
    public void Median_of_an_even_count_is_the_mean_of_the_middle_two()
    {
        var r = New();
        foreach (var ms in new long[] { 10, 20 })
        {
            r.Start("open", 0);
            r.Stop("open", ms);
        }
        Assert.Equal(15, r.Stats("open")!.MedianMs);
    }

    [Fact]
    public void Report_lists_each_measure_by_name_with_its_numbers()
    {
        var r = New();
        r.Start("switch", 0); r.Stop("switch", 20);
        r.Start("open", 0); r.Stop("open", 180);
        var lines = r.Report().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("open", lines[0]);
        Assert.Contains("n=1", lines[0]);
        Assert.Contains("median 180.0 ms", lines[0]);
        Assert.Contains("p95 180.0 ms", lines[0]);
        Assert.Contains("max 180.0 ms", lines[0]);
        Assert.StartsWith("switch", lines[1]);
    }

    [Fact]
    public void Report_is_empty_when_nothing_was_measured()
    {
        Assert.Equal("", New().Report());
    }
}
