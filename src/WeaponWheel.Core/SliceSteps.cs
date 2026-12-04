namespace WeaponWheel.Core;

/// <summary>Tab stepping that skips slices with no windows (empty slots, faded pins).</summary>
public static class SliceSteps
{
    /// <summary>Next slice with windows going by +1 or -1 (wrapping). Stays on current if there is none.</summary>
    public static int Step(IReadOnlyList<int> windowCountPerSlice, int current, int by)
    {
        int n = windowCountPerSlice.Count;
        if (n == 0) return current;
        int dir = by >= 0 ? 1 : -1;
        for (int k = 1; k < n; k++)
        {
            int i = ((current + dir * k) % n + n) % n;
            if (windowCountPerSlice[i] > 0) return i;
        }
        return current;
    }
}
