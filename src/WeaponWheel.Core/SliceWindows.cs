namespace WeaponWheel.Core;

/// <summary>Turns slices of apps into the windows the wheel cycles through and switches to. </summary>
public static class SliceWindows
{
    /// <summary>All windows of a slice's apps, in app order then window order (the More slice holds several apps).</summary>
    public static IReadOnlyList<TWindow> Flatten<TApp, TWindow>(IReadOnlyList<TApp> apps, Func<TApp, IReadOnlyList<TWindow>> windowsOf)
        => apps.SelectMany(windowsOf).ToList();

    /// <summary>The window the selection points at: windowsPerSlice[selection.Slice][selection.Window]. A selection outside the lists is a bug and throws.</summary>
    public static TWindow Target<TWindow>(IReadOnlyList<IReadOnlyList<TWindow>> windowsPerSlice, WheelSelection selection)
        => windowsPerSlice[selection.Slice][selection.Window]; // plain indexing: out of range throws

    /// <summary>False when the selected slice has no windows (empty or faded pin).</summary>
    public static bool TryTarget<TWindow>(IReadOnlyList<IReadOnlyList<TWindow>> windowsPerSlice, WheelSelection selection, out TWindow? target)
    {
        if (windowsPerSlice[selection.Slice].Count == 0)
        {
            target = default;
            return false;
        }
        target = Target(windowsPerSlice, selection);
        return true;
    }
}
