namespace WeaponWheel.Core;

public sealed record Slice<T>(IReadOnlyList<T> Apps, bool IsMore);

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
}
