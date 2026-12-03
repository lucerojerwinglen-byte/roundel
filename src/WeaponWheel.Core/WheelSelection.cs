namespace WeaponWheel.Core;

/// <summary>Which slice, and which window inside it, is selected. Window is 0-based and wraps (Q/E, scroll).</summary>
public sealed class WheelSelection
{
    private readonly IReadOnlyList<int> _windowCountPerSlice;

    public WheelSelection(IReadOnlyList<int> windowCountPerSlice, int startSlice)
    {
        _windowCountPerSlice = windowCountPerSlice;
        Slice = startSlice;
    }

    public int Slice { get; private set; }
    public int Window { get; private set; }

    /// <summary>Moving to a different slice starts at its first window; re-aiming at the same slice keeps the window.</summary>
    public void SelectSlice(int slice)
    {
        if (slice == Slice) return;
        Slice = slice;
        Window = 0;
    }

    public void NextWindow() => Step(1);
    public void PreviousWindow() => Step(-1);

    private void Step(int by)
    {
        int count = Slice >= 0 && Slice < _windowCountPerSlice.Count ? _windowCountPerSlice[Slice] : 0;
        if (count <= 1) { Window = 0; return; }
        Window = ((Window + by) % count + count) % count;
    }
}
