namespace WeaponWheel.Core;

/// <summary>The product name users see (ADR 0007, #32). Use this, never a typed-out name.</summary>
public static class AppInfo
{
    public const string Name = "Roundel";

    /// <summary>Tray tooltip: "Roundel", or "Roundel (paused)".</summary>
    public static string TrayText(bool paused) => paused ? $"{Name} (paused)" : Name;
}
