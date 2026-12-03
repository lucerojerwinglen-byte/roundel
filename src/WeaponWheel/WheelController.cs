using System.Windows.Threading;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>
/// Glue between the keyboard and mouse hooks, the gesture logic (Core) and the wheel window.
/// The hook handlers only update state and return quickly; anything slow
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
    private MouseHook? _mouseHook; // only while the wheel is open

    private bool _altDown, _swallowTabUp, _swallowEscUp, _swallowQUp, _swallowEUp;
    private IReadOnlyList<AppGroup> _groups = new List<AppGroup>(); // apps at open time, kept so a pin change can re-arrange
    private IReadOnlyList<Slice<AppGroup>> _slices = new List<Slice<AppGroup>>();
    // Per slice, its windows in order (a More slice: all windows of all its apps, flattened).
    private List<IReadOnlyList<AppWindow>> _sliceWindows = new();
    private WheelSelection? _selection;
    private static readonly string PinFile = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WeaponWheel", "pins.json");
    // shortcut: reported to trace only; upgrade = tray balloon once the tray ticket (#17) lands
    private PinBoard _pins = PinStore.Load(PinFile, msg => System.Diagnostics.Trace.WriteLine("WeaponWheel: " + msg));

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

        if (vk is Native.VK_Q or Native.VK_E)
        {
            // Q/E cycle windows inside the slice, but only while the wheel is open; otherwise they type normally.
            if (isDown && !_gesture.IsWheelOpen)
            {
                // A fresh press with the wheel closed: forget any up we were waiting to swallow, so it can't get stuck.
                if (vk == Native.VK_E) _swallowEUp = false; else _swallowQUp = false;
                return false;
            }
            if (isDown)
            {
                Queue(_gesture.Cycle(next: vk == Native.VK_E));
                if (vk == Native.VK_E) _swallowEUp = true; else _swallowQUp = true;
                return true;
            }
            if (!isDown && vk == Native.VK_E && _swallowEUp) { _swallowEUp = false; return true; }
            if (!isDown && vk == Native.VK_Q && _swallowQUp) { _swallowQUp = false; return true; }
            return false;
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

    // Runs inside the mouse hook (only installed while the wheel is open): must stay fast. Returns true to swallow.
    // shortcut: one cycle step per wheel message, whatever its size; upgrade = add up deltas to 120 per step if a touchpad or free-spinning wheel cycles too fast.
    private bool OnMouseWheel(uint mouseData)
    {
        if (!_gesture.IsWheelOpen) return false;
        Queue(_gesture.Cycle(next: ScrollWheel.IsNext(mouseData))); // scroll down = next
        return true;
    }

    // Runs inside the mouse hook: right-click while open toggles the selected slice's pin (#14). Returns true to swallow.
    private bool OnRightDown()
    {
        if (!_gesture.IsWheelOpen) return false;
        Queue(_gesture.RightClick());
        return true;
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
                var groups = WindowList.GroupByApp(WindowList.Snapshot(_wheel.Handle));
                _groups = groups;
                ArrangeSlices();
                // Like normal Alt+Tab: start on the previous app, wherever pins put its slice (ADR 0003).
                int start = groups.Count > 1 ? SliceLayout.SliceOf(_slices, groups[1]) : 0;
                if (start < 0 || _sliceWindows[start].Count == 0)
                    start = Math.Max(0, _sliceWindows.FindIndex(w => w.Count > 0));
                _selection = new WheelSelection(_sliceWindows.Select(w => w.Count).ToList(), start);
                Native.GetCursorPos(out _aimOrigin);
                _lastCursor = _aimOrigin;
                Render();
                _wheel.ShowCentredOn(_aimOrigin);
                _mouseHook ??= new MouseHook(OnMouseWheel, OnRightDown, OnPendingRightUpSwallowed); // we're on the UI thread here
                break;

            case GestureCommand.StepNext:
            case GestureCommand.StepPrevious:
                if (_slices.Count == 0 || _selection is null) break;
                int step = cmd == GestureCommand.StepNext ? 1 : -1;
                _selection.SelectSlice(SliceSteps.Step(_sliceWindows.Select(w => w.Count).ToList(), _selection.Slice, step));
                Render();
                break;

            case GestureCommand.CycleNext:
            case GestureCommand.CyclePrevious:
                if (_selection is null) break;
                if (cmd == GestureCommand.CycleNext) _selection.NextWindow(); else _selection.PreviousWindow();
                Render();
                break;

            case GestureCommand.TogglePin:
                TogglePin();
                break;

            case GestureCommand.JumpToLast:
                Close();
                // shortcut: Snapshot also looks up exe paths a quick tap doesn't use (<1 ms); upgrade = look up paths lazily in AppIcons if quick tap ever feels slow.
                var windows = WindowList.Snapshot(_wheel.Handle);
                if (windows.Count > 1) SwitchTo(windows[1].Handle);
                break;

            case GestureCommand.SwitchToSelected:
                Close();
                var shown = ShownWindow();
                if (shown is not null) SwitchTo(shown.Handle);
                break;

            case GestureCommand.Cancel:
                Close();
                break;
        }
    }

    private static string? PinKey(AppGroup g) => g.Windows[0].ExePath;

    private void ArrangeSlices()
    {
        _slices = SliceLayout.Arrange(_groups, PinKey, _pins);
        _sliceWindows = _slices.Select(s => SliceWindows.Flatten(s.Apps, a => a.Windows)).ToList();
    }

    // Right-click on the selected slice: pin or unpin it, save, and redraw at once (#14, ADR 0002/0003).
    // More and empty slices are left alone (PinToggle returns false).
    private void TogglePin()
    {
        if (_selection is null || _slices.Count == 0) return;
        int at = _selection.Slice;
        var slice = _slices[at];
        AppGroup? app = !slice.IsMore && slice.Apps.Count > 0 ? slice.Apps[0] : null;
        int window = _selection.Window;

        if (!PinToggle.Apply(_pins, _slices, at, PinKey)) return;

        try
        {
            SavePins();
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            // shortcut: reported to trace only, the pin still applies for this session; upgrade = tray balloon once #17 lands
            System.Diagnostics.Trace.WriteLine("WeaponWheel: could not save the pin file: " + ex.Message);
        }

        // Unpinning can move apps to other slices: re-arrange, and keep the selection on the same app (and window).
        ArrangeSlices();
        // A faded or empty slice has no app to follow: the selection stays on the same index.
        int now = at;
        if (app is not null)
        {
            now = SliceLayout.SliceOf(_slices, app);
            if (now < 0) throw new InvalidOperationException("Re-arranged slices lost the selected app.");
        }
        _selection = new WheelSelection(_sliceWindows.Select(w => w.Count).ToList(), now);
        if (app is not null)
            for (int i = 0; i < window; i++) _selection.NextWindow();
        Render();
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

        if (_selection is null) return;
        int pick = SliceAim.Pick(cursor.X - _aimOrigin.X, cursor.Y - _aimOrigin.Y, _selection.Slice, SliceLayout.SliceCount, MouseDeadZonePx);
        if (pick != _selection.Slice && pick < _slices.Count)
        {
            _selection.SelectSlice(pick);
            Render();
        }
    }

    /// <summary>The window the selection points at (slice + window inside it). Null when there are no slices or the slice is empty/faded;
    /// a selection outside the lists is a bug and throws.</summary>
    private AppWindow? ShownWindow() =>
        _selection is null || _sliceWindows.Count == 0 || !SliceWindows.TryTarget(_sliceWindows, _selection, out var target) ? null : target;

    private void Render()
    {
        var shown = ShownWindow();
        int index = shown is null ? 0 : _selection!.Window;
        int count = shown is null ? 0 : _sliceWindows[_selection!.Slice].Count;
        _wheel.Render(_slices, _selection?.Slice ?? -1, shown, index, count);
    }

    // Runs inside the mouse hook once the right-button up it was waiting for is swallowed.
    // Close() kept the hook alive for it; remove it now, unless the wheel reopened meanwhile (then it's reused).
    private void OnPendingRightUpSwallowed() =>
        _ui.BeginInvoke(() => { if (!_gesture.IsWheelOpen) RemoveMouseHook(); });

    private void Close()
    {
        // Alt released while the right button is still down: keep the hook so it swallows that button up,
        // or the app under the cursor would open its context menu. OnPendingRightUpSwallowed removes it after.
        if (_mouseHook?.PendingRightUp != true) RemoveMouseHook();
        _timer.Stop();
        _wheel.Hide();
    }

    private void RemoveMouseHook()
    {
        _mouseHook?.Dispose();
        _mouseHook = null;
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

    /// <summary>Saves the pins to %AppData%\WeaponWheel\pins.json. Ticket #14 calls this.</summary>
    internal void SavePins() => PinStore.Save(_pins, PinFile);

    public void Dispose()
    {
        _hook.Dispose();
        RemoveMouseHook();
        _timer.Stop();
        _wheel.Close();
    }
}
