using System.Windows;
using WeaponWheel.Core;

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

        _tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = AppInfo.TrayText(paused: false),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _controller.Notice = text => _tray?.ShowBalloonTip(5000, AppInfo.Name, text, System.Windows.Forms.ToolTipIcon.Warning);
    }

    /// <summary>The Roundel icon (#30), at the size the tray wants (16 px at 100% scaling).
    /// If the embedded file can't be read, fall back to the stock Windows icon rather than no tray at all.</summary>
    private static System.Drawing.Icon LoadTrayIcon()
    {
        try
        {
            using var stream = typeof(App).Assembly.GetManifestResourceStream("roundel.ico");
            if (stream is not null)
                return new System.Drawing.Icon(stream, System.Windows.Forms.SystemInformation.SmallIconSize);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"WeaponWheel: tray icon failed to load: {ex.Message}");
        }
        return System.Drawing.SystemIcons.Application;
    }

    private void TogglePause()
    {
        if (_controller is null || _tray is null || _pauseItem is null) return;
        _controller.SetPaused(!_controller.IsPaused);
        _pauseItem.Text = _controller.IsPaused ? "Resume" : "Pause";
        _tray.Text = AppInfo.TrayText(_controller.IsPaused);
    }

    private void Quit()
    {
        Timing.WriteSummary();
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
