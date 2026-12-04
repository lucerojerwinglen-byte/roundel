namespace WeaponWheel.Core;

/// <summary>Slot number under each icon ("3 / 7") and which slice gets the current-app arc (#18, ADR 0005).</summary>
public static class SlotLabel
{
    /// <summary>Slices that hold an app, the More slice or a faded pin. Empty slots don't count.</summary>
    public static int Total<T>(IReadOnlyList<Slice<T>> slices) => slices.Count(IsFilled);

    /// <summary>"3 / 7" for a filled slice (1-based position, then the total), or just "8" for an empty one.</summary>
    public static string Text<T>(IReadOnlyList<Slice<T>> slices, int index) =>
        IsFilled(slices[index]) ? $"{index + 1} / {Total(slices)}" : $"{index + 1}";

    /// <summary>Index of the slice holding the front app (also in More), or -1 when null or not shown. A faded pin has no running app, so it never matches.</summary>
    public static int CurrentAppSlice<T>(IReadOnlyList<Slice<T>> slices, Func<T, string?> keyOf, string? frontKey)
    {
        if (frontKey is null) return -1;
        for (var i = 0; i < slices.Count; i++)
            if (slices[i].Apps.Any(a => string.Equals(keyOf(a), frontKey, StringComparison.OrdinalIgnoreCase))) return i;
        return -1;
    }

    private static bool IsFilled<T>(Slice<T> s) => s.Apps.Count > 0 || s.FadedPinKey is not null;
}
