using System.Diagnostics;
using System.Globalization;
using System.IO;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>
/// Latency marks (#34). OFF unless the environment variable ROUNDEL_TIMING=1 is set, so normal runs
/// do nothing and write nothing. When on, each finished span is appended to %TEMP%\roundel-timing.txt
/// and a summary is added when the app quits. Called on the UI thread only (the hooks run there too).
/// </summary>
internal static class Timing
{
    private static readonly LatencyRecorder? Recorder =
        Environment.GetEnvironmentVariable("ROUNDEL_TIMING") == "1" ? new LatencyRecorder(Stopwatch.Frequency) : null;

    private static readonly string LogFile = Path.Combine(Path.GetTempPath(), "roundel-timing.txt");

    public static bool Enabled => Recorder is not null;

    // .NET cleanup (garbage collection) state when "open-work" began, to see what one open costs in objects and pauses (#42).
    private static int _gc0, _gc1, _gc2;
    private static TimeSpan _gcPause;
    private static long _allocated;

    public static void Start(string measure)
    {
        if (Recorder is null) return;
        if (measure == "open-work")
        {
            (_gc0, _gc1, _gc2) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
            _gcPause = GC.GetTotalPauseDuration();
            _allocated = GC.GetAllocatedBytesForCurrentThread();
        }
        Recorder.Start(measure, Stopwatch.GetTimestamp());
    }

    public static void Stop(string measure)
    {
        if (Recorder is null) return;
        var ms = Recorder.Stop(measure, Stopwatch.GetTimestamp());
        if (ms is null) return;
        using var self = Process.GetCurrentProcess();
        string gc = measure != "open-work" ? "" : string.Create(CultureInfo.InvariantCulture,
            $"   gc0+{GC.CollectionCount(0) - _gc0} gc1+{GC.CollectionCount(1) - _gc1} gc2+{GC.CollectionCount(2) - _gc2}" +
            $" pause {(GC.GetTotalPauseDuration() - _gcPause).TotalMilliseconds:F1} ms" +
            $" alloc {(GC.GetAllocatedBytesForCurrentThread() - _allocated) / 1048576.0:F1} MB");
        Append(string.Create(CultureInfo.InvariantCulture,
            $"{DateTime.Now:HH:mm:ss.fff}  {measure,-10} {ms.Value,7:F1} ms   private {self.PrivateMemorySize64 / 1048576.0:F0} MB{gc}"));
    }

    /// <summary>Adds the per-measure summary (count, median, p95, max) to the log. Called when the app quits.</summary>
    public static void WriteSummary()
    {
        if (Recorder is null) return;
        var report = Recorder.Report();
        if (report.Length > 0) Append("--- summary ---\n" + report);
    }

    private static void Append(string text)
    {
        try { File.AppendAllText(LogFile, text + "\n"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine("Roundel: could not write the timing log: " + ex.Message);
        }
    }
}
