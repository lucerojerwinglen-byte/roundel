namespace WeaponWheel.Core;

/// <summary>How dark the dim layer behind the wheel is while it fades in or out (#16, ADR 0005).</summary>
public static class BackdropFade
{
    public const int DurationMs = 160;
    public const double DimOpacity = 0.5;

    /// <summary>
    /// The dim layer's opacity <paramref name="elapsedMs"/> after a fade started. Opening goes 0 to
    /// <see cref="DimOpacity"/> with an ease-out (1 - (1 - p)^2); closing is the same curve read backwards in value
    /// (DimOpacity minus the opening value). Time before the start or after the end is clamped.
    /// </summary>
    public static double Opacity(long elapsedMs, bool opening)
    {
        double p = Math.Clamp(elapsedMs / (double)DurationMs, 0, 1);
        double eased = 1 - (1 - p) * (1 - p);
        return opening ? DimOpacity * eased : DimOpacity * (1 - eased);
    }
}
