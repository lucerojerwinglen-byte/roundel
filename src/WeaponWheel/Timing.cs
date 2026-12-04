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

    public static void Start(string measure) => Recorder?.Start(measure, Stopwatch.GetTimestamp());

    public static void Stop(string measure)
    {
        if (Recorder is null) return;
        var ms = Recorder.Stop(measure, Stopwatch.GetTimestamp());
        if (ms is null) return;
        using var self = Process.GetCurrentProcess();
        Append(string.Create(CultureInfo.InvariantCulture,
            $"{DateTime.Now:HH:mm:ss.fff}  {measure,-10} {ms.Value,7:F1} ms   private {self.PrivateMemorySize64 / 1048576.0:F0} MB"));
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
