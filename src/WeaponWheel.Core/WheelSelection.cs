namespace WeaponWheel.Core;

/// <summary>Which slice, and which window inside it, is selected. Window is 0-based and wraps (Q/E, scroll).</summary>
public sealed class WheelSelection
{
    private readonly int[] _windowCountPerSlice; // a copy: closing a window changes its slice's count

    public WheelSelection(IReadOnlyList<int> windowCountPerSlice, int startSlice)
    {
        _windowCountPerSlice = windowCountPerSlice.ToArray();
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

    private int CurrentCount => Slice >= 0 && Slice < _windowCountPerSlice.Length ? _windowCountPerSlice[Slice] : 0;

    private void Step(int by)
    {
        int count = CurrentCount;
        if (count <= 1) { Window = 0; return; }
        Window = ((Window + by) % count + count) % count;
    }

    /// <summary>The selected window closed (#15): its slice has one window fewer. The index stays, so the next window
    /// slides into it; closing the last one wraps to the first.</summary>
    public void WindowClosed()
    {
        if (CurrentCount == 0) return;
        _windowCountPerSlice[Slice]--;
        if (Window >= CurrentCount) Window = 0;
    }

    /// <summary>True when the selected slice has no windows (all closed, or it never had any).</summary>
    public bool IsSliceEmpty => CurrentCount == 0;
}
