namespace WeaponWheel.Core;

/// <summary>Sizes and angles of the 8-slice wheel (ADR 0005). Angles are degrees in screen space (Y down, clockwise).</summary>
public static class WheelGeometry
{
    public const double Size = 560, OuterRadius = 262, InnerRadius = 149, GapDegrees = 0.9, ContentRadius = 196;

    public static double CentreAngle(int slice) => -90 + 45 * slice;

    public static (double Start, double End) WedgeAngles(int slice)
    {
        double centre = CentreAngle(slice);
        return (centre - 22.5 + GapDegrees, centre + 22.5 - GapDegrees);
    }

    public static (double X, double Y) ContentOffset(int slice)
    {
        double radians = CentreAngle(slice) * Math.PI / 180;
        return (ContentRadius * Math.Cos(radians), ContentRadius * Math.Sin(radians));
    }
}
