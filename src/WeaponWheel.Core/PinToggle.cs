namespace WeaponWheel.Core;

/// <summary>Right-click on a slice pins or unpins its app (#14, ADR 0003).</summary>
public static class PinToggle
{
    /// <summary>
    /// A pinned slice (live or faded) gets unpinned; an unpinned slice holding one app gets that app pinned there.
    /// The More slice, an empty unpinned slice, or an app with no key does nothing.
    /// Returns true when the board changed (the caller should save and redraw).
    /// </summary>
    public static bool Apply<T>(PinBoard pins, IReadOnlyList<Slice<T>> slices, int slice, Func<T, string?> keyOf)
    {
        if (slice < 0 || slice >= slices.Count || slice == PinBoard.UnpinnableSlice) return false;
        var target = slices[slice];
        if (target.IsMore) return false;

        if (pins.Pins.ContainsKey(slice))
        {
            pins.Unpin(slice);
            return true;
        }

        if (target.Apps.Count == 0) return false;
        var key = keyOf(target.Apps[0]);
        return key is not null && pins.TryPin(slice, key);
    }
}
