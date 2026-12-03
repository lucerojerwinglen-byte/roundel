namespace WeaponWheel.Core;

/// <summary>Reads the mouse-wheel direction from a low-level mouse hook.</summary>
public static class ScrollWheel
{
    /// <summary>True when the wheel turned down (towards the user): the signed high word of mouseData is negative.</summary>
    public static bool IsNext(uint mouseData) => (short)(mouseData >> 16) < 0;
}
