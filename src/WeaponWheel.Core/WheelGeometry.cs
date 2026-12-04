namespace WeaponWheel.Core;

/// <summary>Sizes and angles of the 8-slice wheel (ADR 0005). Angles are degrees in screen space (Y down, clockwise).</summary>
public static class WheelGeometry
{
    public const double Size = 600, OuterRadius = 262, InnerRadius = 149, GapDegrees = 0.9, ContentRadius = 196;

    public static double CentreAngle(int slice) => -90 + 45 * slice;

    public static (double Start, double End) WedgeAngles(int slice)
    {
        double centre = CentreAngle(slice);
        return (centre - 22.5 + GapDegrees, centre + 22.5 - GapDegrees);
    }

    /// <summary>The aimed slice slides this far straight out (#22).</summary>
    public const double PopDistance = 10;

    /// <summary>The aimed wedge's outer edge grows by PopGrow; its glow blurs GlowRadius px (#22).</summary>
    public const double PopGrow = 6, GlowRadius = 18;

    public static (double X, double Y) PopOffset(int slice)
    {
        double radians = CentreAngle(slice) * Math.PI / 180;
        return (PopDistance * Math.Cos(radians), PopDistance * Math.Sin(radians));
    }

    /// <summary>Dividers stop 16 px short of the hub and the rim (#22).</summary>
    public static (double Inner, double Outer) DividerSpan() => (InnerRadius + 16, OuterRadius - 16);

    public static (double X, double Y) ContentOffset(int slice)
    {
        double radians = CentreAngle(slice) * Math.PI / 180;
        return (ContentRadius * Math.Cos(radians), ContentRadius * Math.Sin(radians));
    }
}
