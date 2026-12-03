namespace WeaponWheel.Core;

/// <summary>The count badge on a slice: window count on a normal slice, app count on the More slice.</summary>
public static class SliceBadge
{
    /// <summary>"" means no badge. A normal slice with one window needs none; More always shows its count.</summary>
    public static string Text(int count, bool isMore)
    {
        if (count <= 0) return "";
        if (!isMore && count == 1) return "";
        return count.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
