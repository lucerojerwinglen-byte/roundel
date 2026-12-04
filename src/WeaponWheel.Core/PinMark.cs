namespace WeaponWheel.Core;

/// <summary>Shows pins on the wheel: the corner pin mark and the "pinned / unpinned" message (#21).</summary>
public static class PinMark
{
    // SliceLayout.Arrange always puts a pinned app (live or faded) on its pinned slice, so the pins alone decide.
    public static bool Shows<T>(PinBoard pins, IReadOnlyList<Slice<T>> slices, int index) =>
        index >= 0 && index < slices.Count && !slices[index].IsMore && pins.Pins.ContainsKey(index);

    public static string Message(bool pinned, int slice) =>
        pinned ? $"PINNED TO SLOT {slice + 1}" : "UNPINNED";
}
