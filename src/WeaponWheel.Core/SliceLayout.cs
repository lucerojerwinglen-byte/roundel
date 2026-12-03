namespace WeaponWheel.Core;

/// <summary>FadedPinKey != null: the slice is pinned to an app that isn't running (Apps is empty).</summary>
public sealed record Slice<T>(IReadOnlyList<T> Apps, bool IsMore, string? FadedPinKey = null);

/// <summary>Arranges apps into the wheel's 8 slices, with a More slice when needed (ADR 0002).</summary>
public static class SliceLayout
{
    public const int SliceCount = 8;

    /// <summary>Up to 8 apps: one slice each. More: 7 single slices, then a More slice holding the rest.</summary>
    public static IReadOnlyList<Slice<T>> Arrange<T>(IReadOnlyList<T> appsInRecentOrder)
    {
        if (appsInRecentOrder.Count <= SliceCount)
            return appsInRecentOrder.Select(a => new Slice<T>(new[] { a }, false)).ToList();

        var slices = appsInRecentOrder.Take(SliceCount - 1)
            .Select(a => new Slice<T>(new[] { a }, false))
            .ToList();
        slices.Add(new Slice<T>(appsInRecentOrder.Skip(SliceCount - 1).ToList(), true));
        return slices;
    }

    /// <summary>Pinned + recent layout (ADR 0002). Always 8 slices.</summary>
    public static IReadOnlyList<Slice<T>> Arrange<T>(IReadOnlyList<T> appsInRecentOrder, Func<T, string?> keyOf, PinBoard pins)
    {
        var slots = new Slice<T>?[SliceCount];
        var placed = new HashSet<int>(); // indexes into appsInRecentOrder

        foreach (var (slice, key) in pins.Pins)
        {
            if (slice < 0 || slice >= SliceCount) continue;
            var idx = -1;
            for (var i = 0; i < appsInRecentOrder.Count; i++)
            {
                var k = keyOf(appsInRecentOrder[i]);
                if (k != null && !placed.Contains(i) && string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
            }
            if (idx >= 0)
            {
                placed.Add(idx);
                slots[slice] = new Slice<T>(new[] { appsInRecentOrder[idx] }, false);
            }
            else
            {
                slots[slice] = new Slice<T>(Array.Empty<T>(), false, key);
            }
        }

        var rest = Enumerable.Range(0, appsInRecentOrder.Count).Where(i => !placed.Contains(i)).Select(i => appsInRecentOrder[i]).ToList();
        var free = Enumerable.Range(0, SliceCount).Where(s => slots[s] == null).ToList();
        for (var n = 0; n < free.Count && n < rest.Count; n++)
        {
            var isLast = n == free.Count - 1;
            slots[free[n]] = isLast && rest.Count > free.Count
                ? new Slice<T>(rest.Skip(n).ToList(), true)
                : new Slice<T>(new[] { rest[n] }, false);
        }

        return slots.Select(s => s ?? new Slice<T>(Array.Empty<T>(), false)).ToList();
    }

    /// <summary>Index of the slice holding app (a More slice counts), or -1 if none.</summary>
    public static int SliceOf<T>(IReadOnlyList<Slice<T>> slices, T app)
    {
        for (var i = 0; i < slices.Count; i++)
            if (slices[i].Apps.Contains(app, EqualityComparer<T>.Default)) return i;
        return -1;
    }
}
