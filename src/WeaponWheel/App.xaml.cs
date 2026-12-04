using System.Windows;

namespace WeaponWheel;

/// <summary>No main window: the app sits in the background until Alt+Tab.
/// A tray icon (#17) offers Pause/Resume and Quit.</summary>
public partial class App : Application
{
    private WheelController? _controller;
    private System.Windows.Forms.NotifyIcon? _tray;
    private System.Windows.Forms.ToolStripMenuItem? _pauseItem;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _controller = new WheelController();

        _pauseItem = new System.Windows.Forms.ToolStripMenuItem("Pause");
        _pauseItem.Click += (_, _) => TogglePause();
        var quitItem = new System.Windows.Forms.ToolStripMenuItem("Quit");
        quitItem.Click += (_, _) => Quit();
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add(_pauseItem);
        menu.Items.Add(quitItem);

        // shortcut: stock Windows app icon; upgrade = a real Weapon Wheel icon file once there is one.
        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Weapon Wheel",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _controller.Notice = text => _tray?.ShowBalloonTip(5000, "Weapon Wheel", text, System.Windows.Forms.ToolTipIcon.Warning);
    }

    private void TogglePause()
    {
        if (_controller is null || _tray is null || _pauseItem is null) return;
        _controller.SetPaused(!_controller.IsPaused);
        _pauseItem.Text = _controller.IsPaused ? "Resume" : "Pause";
        _tray.Text = _controller.IsPaused ? "Weapon Wheel (paused)" : "Weapon Wheel";
    }

    private void Quit()
    {
        DisposeTray();
        _controller?.Dispose(); // removes the hooks and closes the backdrop and wheel windows
        _controller = null;
        Shutdown();
    }

    private void DisposeTray()
    {
        if (_tray is null) return;
        _tray.Visible = false; // or Windows keeps a ghost icon until the mouse passes over it
        _tray.Dispose();
        _tray = null;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        DisposeTray();
        _controller?.Dispose();
        base.OnExit(e);
    }
}
