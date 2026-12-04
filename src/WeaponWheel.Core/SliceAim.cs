namespace WeaponWheel.Core;

/// <summary>Turns "how far the mouse moved since the wheel opened" into a slice number.</summary>
/// <remarks>Slice 0 is at the top, then clockwise. Screen Y grows downward.
/// Movement shorter than <paramref name="deadZone"/> pixels keeps the current slice,
/// so a shaky hand doesn't flicker the selection.</remarks>
public static class SliceAim
{
    public static int Pick(double dx, double dy, int current, int sliceCount = 8, double deadZone = 10)
    {
        if (Math.Sqrt(dx * dx + dy * dy) < deadZone) return current;

        // atan2(dx, -dy): 0° = straight up, growing clockwise.
        double degrees = Math.Atan2(dx, -dy) * 180 / Math.PI;
        if (degrees < 0) degrees += 360;

        double sliceWidth = 360.0 / sliceCount;
        // Shift by half a slice so slice 0 is centred on "up", not starting at it.
        return (int)Math.Floor((degrees + sliceWidth / 2) / sliceWidth) % sliceCount;
    }

    /// <summary>The slice the cursor is over, given its offset from the wheel's centre (#35, ADR 0003).
    /// Only the ring between the hub and the rim counts; over the hub or outside the circle the current slice stays,
    /// so a mouse resting elsewhere on screen never moves the selection. Edges count as inside.</summary>
    public static int PickOnWheel(double dx, double dy, int current, double innerRadius, double outerRadius, int sliceCount = 8)
    {
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < innerRadius || distance > outerRadius) return current;
        return Pick(dx, dy, current, sliceCount, deadZone: 0);
    }
}
