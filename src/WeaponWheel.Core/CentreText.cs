namespace WeaponWheel.Core;

/// <summary>What the disc centre says for the aimed slice (#20).</summary>
public static class CentreText
{
    /// <summary>"C:\...\spotify.exe" gives "Spotify": file name without extension, first letter upper-case. Null or empty gives "?".</summary>
    public static string AppNameFromPath(string? exePath)
    {
        if (string.IsNullOrEmpty(exePath)) return "?";
        var name = Path.GetFileNameWithoutExtension(exePath);
        return AppNameFromProcessName(name);
    }

    /// <summary>The one naming rule: "spotify" gives "Spotify" (first letter upper-case). Null or empty gives "?".</summary>
    public static string AppNameFromProcessName(string? name)
    {
        if (string.IsNullOrEmpty(name)) return "?";
        return char.ToUpperInvariant(name[0]) + name.Substring(1);
    }

    /// <summary>
    /// Shown window: (appName, title). No window but a faded pin: (name from the pin key, "Not running").
    /// Nothing aimed: ("", "Aim at an app").
    /// </summary>
    public static (string Name, string Title) For(string? shownAppName, string? shownTitle, string? fadedPinKey)
    {
        if (shownAppName != null) return (shownAppName, shownTitle ?? "");
        if (fadedPinKey != null) return (AppNameFromPath(fadedPinKey), "Not running");
        return ("", "Aim at an app");
    }
}
