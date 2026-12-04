using System.Globalization;

namespace WeaponWheel.Core;

/// <summary>Summary of one measure's samples, all in milliseconds (#34).</summary>
public sealed record LatencyStats(int Count, double MinMs, double MedianMs, double P95Ms, double MaxMs);

/// <summary>
/// Times named spans ("open": Tab pressed to wheel on screen; "switch": Alt released to app in front).
/// Pure logic: the caller passes timestamps (Stopwatch ticks) so tests need no clock.
/// </summary>
public sealed class LatencyRecorder
{
    private readonly long _ticksPerSecond;
    private readonly Dictionary<string, long> _started = new();
    private readonly SortedDictionary<string, List<double>> _samples = new(StringComparer.Ordinal);

    public LatencyRecorder(long ticksPerSecond) => _ticksPerSecond = ticksPerSecond;

    /// <summary>Begins a span. A second Start before a Stop replaces the first (a quick tap never reaches its Stop).</summary>
    public void Start(string measure, long timestamp) => _started[measure] = timestamp;

    /// <summary>Ends a span and returns its length in ms; null (nothing recorded) if it was never started or already stopped.</summary>
    public double? Stop(string measure, long timestamp)
    {
        if (!_started.Remove(measure, out var start)) return null;
        double ms = (timestamp - start) * 1000.0 / _ticksPerSecond;
        if (!_samples.TryGetValue(measure, out var list)) _samples[measure] = list = new List<double>();
        list.Add(ms);
        return ms;
    }

    public LatencyStats? Stats(string measure)
    {
        if (!_samples.TryGetValue(measure, out var list) || list.Count == 0) return null;
        var sorted = list.OrderBy(x => x).ToList();
        int n = sorted.Count;
        double median = n % 2 == 1 ? sorted[n / 2] : (sorted[n / 2 - 1] + sorted[n / 2]) / 2;
        int rank = (int)Math.Ceiling(0.95 * n); // nearest rank, 1-based
        return new LatencyStats(n, sorted[0], median, sorted[rank - 1], sorted[n - 1]);
    }

    /// <summary>One line per measure, by name: "open  n=5  min 10.0 ms  median 30.0 ms  p95 100.0 ms  max 100.0 ms".</summary>
    public string Report()
    {
        var lines = new List<string>();
        foreach (var name in _samples.Keys)
        {
            var s = Stats(name)!;
            lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"{name}  n={s.Count}  min {s.MinMs:F1} ms  median {s.MedianMs:F1} ms  p95 {s.P95Ms:F1} ms  max {s.MaxMs:F1} ms"));
        }
        return string.Join("\n", lines);
    }
}
