namespace WeaponWheel.Core;

public enum FailureKind { PinSaveFailed, WindowCloseRefused }

/// <summary>Turns a failure into the tray balloon text, once per kind per session (#19).</summary>
public sealed class FailureNotices
{
    private readonly HashSet<FailureKind> _reported = new();

    public string? Report(FailureKind kind)
    {
        if (!_reported.Add(kind)) return null;
        return kind switch
        {
            FailureKind.PinSaveFailed => $"Couldn't save your pins. They work until you restart {AppInfo.Name}.",
            FailureKind.WindowCloseRefused => "Couldn't close that window. It may be running as administrator.",
            _ => $"Something went wrong in {AppInfo.Name}."
        };
    }
}
