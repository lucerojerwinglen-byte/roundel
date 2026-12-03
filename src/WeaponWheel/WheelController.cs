using System.Windows.Threading;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>
/// Glue between the keyboard hook, the gesture logic (Core) and the wheel window.
/// The hook handler only updates state and returns quickly; anything slow
/// (listing windows, drawing) is queued onto the UI thread.
/// </summary>
internal sealed class WheelController : IDisposable
{
    private const double MouseDeadZonePx = 25;

    private readonly AltTabGesture _gesture = new();
    private readonly WheelWindow _wheel = new();
    private readonly DispatcherTimer _timer;
    private readonly Dispatcher _ui;
    private readonly KeyboardHook _hook;

    private bool _altDown, _swallowTabUp, _swallowEscUp;
    private IReadOnlyList<Slice<AppGroup>> _slices = new List<Slice<AppGroup>>();
    private int _selected = -1;
    private Native.POINT _aimOrigin, _lastCursor;

    public WheelController()
    {
        _ui = Dispatcher.CurrentDispatcher;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(15), DispatcherPriority.Input, OnTick, _ui);
        _hook = new KeyboardHook(OnKey);
    }

    // Runs inside the hook: must stay fast. Returns true to swallow the key.
    private bool OnKey(int vk, bool isDown)
    {
        long now = Environment.TickCount64;

        if (vk is Native.VK_LMENU or Native.VK_RMENU)
        {
            if (isDown)
            {
                if (!_altDown) _gesture.AltDown();
                _altDown = true;
            }
            else
            {
                _altDown = false;
                Queue(_gesture.AltUp(now));
            }
            return false; // Alt itself always passes through, or it would get "stuck".
        }

        if (vk == Native.VK_TAB && (_altDown || _swallowTabUp))
        {
            if (isDown)
            {
                bool wasActive = _gesture.IsActive;
                bool shift = (Native.GetAsyncKeyState(Native.VK_SHIFT) & 0x8000) != 0;
                var cmd = _gesture.Tab(now, shift);
                if (!wasActive && _gesture.IsActive)
                {
                    // The app in front saw "Alt down" but not Tab. Without this fake key,
                    // releasing Alt would open its menu bar.
                    Native.SendDummyKey();
                    _ui.BeginInvoke(() => _timer.Start());
                }
                Queue(cmd);
                _swallowTabUp = true;
            }
            else
            {
                _swallowTabUp = false;
            }
            return true;
        }

        if (vk == Native.VK_ESCAPE)
        {
            if (isDown && _gesture.IsActive)
            {
                Queue(_gesture.Escape());
                _swallowEscUp = true;
                return true;
            }
            if (!isDown && _swallowEscUp)
            {
                _swallowEscUp = false;
                return true;
            }
        }

        return false;
    }

    private void Queue(GestureCommand cmd)
    {
        if (cmd != GestureCommand.None) _ui.BeginInvoke(() => Handle(cmd));
    }

    private void Handle(GestureCommand cmd)
    {
        switch (cmd)
        {
            case GestureCommand.OpenWheel:
                _slices = SliceLayout.Arrange(WindowList.GroupByApp(WindowList.Snapshot(_wheel.Handle)));
                // Like normal Alt+Tab: start on the previous app (slice 0 is the one you're in).
                _selected = _slices.Count > 1 ? 1 : 0;
                Native.GetCursorPos(out _aimOrigin);
                _lastCursor = _aimOrigin;
                _wheel.Render(_slices, _selected);
                _wheel.ShowCentredOn(_aimOrigin);
                break;

            case GestureCommand.StepNext:
            case GestureCommand.StepPrevious:
                if (_slices.Count == 0) break;
                int step = cmd == GestureCommand.StepNext ? 1 : -1;
                _selected = ((_selected + step) % _slices.Count + _slices.Count) % _slices.Count;
                _wheel.Render(_slices, _selected);
                break;

            case GestureCommand.JumpToLast:
                Close();
                // shortcut: Snapshot also looks up exe paths a quick tap doesn't use (<1 ms); upgrade = look up paths lazily in AppIcons if quick tap ever feels slow.
                var windows = WindowList.Snapshot(_wheel.Handle);
                if (windows.Count > 1) SwitchTo(windows[1].Handle);
                break;

            case GestureCommand.SwitchToSelected:
                Close();
                if (_selected >= 0 && _selected < _slices.Count) SwitchTo(_slices[_selected].Apps[0].Windows[0].Handle);
                break;

            case GestureCommand.Cancel:
                Close();
                break;
        }
    }

    // Every 15 ms while active: open the wheel once Alt+Tab has been held long enough, and follow the mouse.
    private void OnTick(object? sender, EventArgs e)
    {
        if (!_gesture.IsActive)
        {
            _timer.Stop();
            return;
        }

        Handle(_gesture.Tick(Environment.TickCount64));
        if (!_gesture.IsWheelOpen) return;

        Native.GetCursorPos(out var cursor);
        // Only aim when the mouse actually moved, so Tab stepping isn't overridden by a still mouse.
        if (cursor.X == _lastCursor.X && cursor.Y == _lastCursor.Y) return;
        _lastCursor = cursor;

        int pick = SliceAim.Pick(cursor.X - _aimOrigin.X, cursor.Y - _aimOrigin.Y, _selected, SliceLayout.SliceCount, MouseDeadZonePx);
        if (pick != _selected && pick < _slices.Count)
        {
            _selected = pick;
            _wheel.Render(_slices, _selected);
        }
    }

    private void Close()
    {
        _timer.Stop();
        _wheel.Hide();
    }

    private static void SwitchTo(IntPtr hWnd)
    {
        if (Native.IsIconic(hWnd)) Native.ShowWindow(hWnd, Native.SW_RESTORE);
        // Windows only lets the app that got the latest input bring a window to the front.
        // A fake key press makes that us.
        Native.SendDummyKey();
        if (!Native.SetForegroundWindow(hWnd) || Native.GetForegroundWindow() != hWnd)
            Native.SwitchToThisWindow(hWnd, true);
    }

    public void Dispose()
    {
        _hook.Dispose();
        _timer.Stop();
        _wheel.Close();
    }
}
