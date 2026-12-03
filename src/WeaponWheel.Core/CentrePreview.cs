namespace WeaponWheel.Core;

/// <summary>Fits a window thumbnail into the centre box, keeping its aspect ratio.</summary>
public static class ThumbnailFit
{
    /// <summary>
    /// Largest rect with the source's aspect ratio that fits inside the box, centred.
    /// Coordinates are relative to the box's top-left. An empty source gives (0,0,0,0).
    /// </summary>
    public static (double X, double Y, double Width, double Height) Fit(double sourceWidth, double sourceHeight, double boxWidth, double boxHeight)
    {
        if (sourceWidth <= 0 || sourceHeight <= 0 || boxWidth <= 0 || boxHeight <= 0)
            return (0, 0, 0, 0);

        double scale = Math.Min(boxWidth / sourceWidth, boxHeight / sourceHeight);
        double w = sourceWidth * scale;
        double h = sourceHeight * scale;
        return ((boxWidth - w) / 2, (boxHeight - h) / 2, w, h);
    }
}

/// <summary>The "‹ 2 / 3 ›" text under the centre preview.</summary>
public static class WindowPosition
{
    /// <summary>"‹ {index+1} / {count} ›", or "" when the slice has one window or none.</summary>
    public static string Text(int index, int count)
        => count <= 1 ? "" : $"‹ {index + 1} / {count} ›";
}
