using System.Windows;

namespace WeaponWheel;

/// <summary>No main window: the app sits in the background until Alt+Tab.
/// Ticket #1 has no tray icon yet; stop it with: Stop-Process -Name WeaponWheel</summary>
public partial class App : Application
{
    private WheelController? _controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _controller = new WheelController();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        base.OnExit(e);
    }
}
