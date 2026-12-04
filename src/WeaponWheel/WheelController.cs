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
    private readonly AltTabGesture _gesture = new();
    private readonly WheelWindow _wheel = new();
    private readonly BackdropWindow _backdrop = new(); // dim behind the wheel (#16, #23)
    private readonly DispatcherTimer _timer;
    private readonly Dispatcher _ui;
    private readonly KeyboardHook _hook;
    private MouseHook? _mouseHook; // only while the wheel is open

    private bool _altDown, _swallowTabUp, _swallowEscUp, _swallowQUp, _swallowEUp, _swallowWUp;
    private IReadOnlyList<AppGroup> _groups = new List<AppGroup>(); // apps at open time, kept so a pin change can re-arrange
    private IReadOnlyList<Slice<AppGroup>> _slices = new List<Slice<AppGroup>>();
    // Per slice, its windows in order (a More slice: all windows of all its apps, flattened).
    private List<IReadOnlyList<AppWindow>> _sliceWindows = new();
    private WheelSelection? _selection;
    private string? _frontKey; // pin key of the app in front when the wheel opened (groups[0]), for the current-app arc (#18)
    private static readonly string PinFile = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WeaponWheel", "pins.json");
    // shortcut: reported to trace only, no balloon: the tray icon doesn't exist yet while the controller loads; upgrade = queue the message until App has created the tray.
    private PinBoard _pins = PinStore.Load(PinFile, msg => System.Diagnostics.Trace.WriteLine("WeaponWheel: " + msg));

    private readonly FailureNotices _notices = new(); // once-per-kind tray balloons (#19)
    internal Action<string>? Notice { get; set; } // set by App once the tray exists; called on the UI thread

    private void Fail(FailureKind kind)
    {
        var text = _notices.Report(kind);
        if (text is not null) Notice?.Invoke(text);
    }

    private string? _pinMessage; // "PINNED TO SLOT n" / "UNPINNED" in the centre after a right-click (#21)

    private Native.POINT _aimOrigin, _lastCursor;

    public WheelController()
    {
        _ui = Dispatcher.CurrentDispatcher;
        // The backdrop owns the wheel (set before the wheel's handle exists), so the order is always
        // backdrop < wheel < live thumbnail host. Pre-shown offscreen so opening only moves it.
        _backdrop.Prepare();
        new System.Windows.Interop.WindowInteropHelper(_wheel).Owner = _backdrop.Handle;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(15), DispatcherPriority.Input, OnTick, _ui);
        _hook = new KeyboardHook(OnKey);
        // Once the app is idle: draw the wheel offscreen one time so the first Alt+Tab isn't the slow one (#36).
        _ui.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(WarmUp));
    }

    private void WarmUp()
    {
        if (_gesture.IsActive) return; // the user is already using it; the real open does the work
        Timing.Start("warm-up");
        try
        {
            var groups = WindowList.GroupByApp(WindowList.Snapshot(_wheel.Handle));
            _groups = groups;
            _frontKey = groups.Count > 0 ? PinKey(groups[0]) : null;
            ArrangeSlices();
            _selection = new WheelSelection(_sliceWindows.Select(w => w.Count).ToList(), Math.Max(0, _sliceWindows.FindIndex(w => w.Count > 0)));
            _wheel.WarmUp(Render);
        }
        catch (Exception ex)
        {
            // A warm-up is only an optimisation: whatever goes wrong here, the first real open simply does the work itself.
            System.Diagnostics.Trace.WriteLine("Roundel: warm-up failed: " + ex.Message);
        }
        finally
        {
            _selection = null;
        }
        Timing.Stop("warm-up");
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
                var up = _gesture.AltUp(now);
                // "switch" = Alt released to chosen app in front; "jump" = the same for a quick tap (no wheel).
                if (up == GestureCommand.SwitchToSelected) Timing.Start("switch");
                else if (up == GestureCommand.JumpToLast) Timing.Start("jump");
                Queue(up);
            }
            return false; // Alt itself always passes through, or it would get "stuck".
        }

        if (vk == Native.VK_TAB && (_altDown || _swallowTabUp))
        {
            if (_gesture.IsPaused)
            {
                // Paused (#17): Windows keeps Alt+Tab. Only swallow the up of a Tab whose down we swallowed before the pause.
                if (isDown) { _swallowTabUp = false; return false; }
                if (_swallowTabUp) { _swallowTabUp = false; return true; }
                return false;
            }

            if (isDown)
            {
                bool wasActive = _gesture.IsActive;
                bool shift = (Native.GetAsyncKeyState(Native.VK_SHIFT) & 0x8000) != 0;
                var cmd = _gesture.Tab(now, shift);
                if (!wasActive && _gesture.IsActive)
                {
                    Timing.Start("open");      // first Tab to wheel on screen (includes the 100 ms hold, by design)
                    Timing.Start("open-wait"); // first Tab to the moment we start opening (hold + timer tick + a busy UI thread)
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

        if (vk == Native.VK_W)
        {
            // W closes the centre window (#15), but only while the wheel is open; otherwise it types normally.
            if (isDown && !_gesture.IsWheelOpen) { _swallowWUp = false; return false; }
            if (isDown)
            {
                // Holding W sends repeat downs: act only on the first, or one hold would close window after window.
                if (!_swallowWUp) Queue(_gesture.CloseKey());
                _swallowWUp = true;
                return true;
            }
            if (_swallowWUp) { _swallowWUp = false; return true; }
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
    // shortcut: one step per wheel message, whatever its size; upgrade = add up deltas to 120 per step if a touchpad or free-spinning wheel steps too fast.
    private bool OnMouseWheel(uint mouseData)
    {
        if (!_gesture.IsWheelOpen) return false;
        Queue(_gesture.Scroll(next: ScrollWheel.IsNext(mouseData))); // scroll down = next app (#35); Q/E cycle windows
        return true;
    }

    // Runs inside the mouse hook: right-click while open toggles the selected slice's pin (#14). Returns true to swallow.
    private bool OnRightDown()
    {
        if (!_gesture.IsWheelOpen) return false;
        Queue(_gesture.RightClick());
        return true;
    }

    // Runs inside the mouse hook: middle-click while open closes the centre window (#15). Returns true to swallow.
    private bool OnMiddleDown()
    {
        if (!_gesture.IsWheelOpen) return false;
        Queue(_gesture.CloseKey());
        return true;
    }

    private void Queue(GestureCommand cmd)
    {
        if (cmd != GestureCommand.None) _ui.BeginInvoke(() => Handle(cmd));
    }

    private void Handle(GestureCommand cmd)
    {
        // None comes every tick and must not clear the message; TogglePin sets it. Any other action clears it (#21).
        if (cmd is not (GestureCommand.None or GestureCommand.TogglePin)) _pinMessage = null;
        switch (cmd)
        {
            case GestureCommand.OpenWheel:
                Timing.Stop("open-wait");
                Timing.Start("open-work"); // the real cost of opening: list windows, draw, show
                var groups = WindowList.GroupByApp(WindowList.Snapshot(_wheel.Handle));
                _groups = groups;
                _frontKey = groups.Count > 0 ? PinKey(groups[0]) : null;
                ArrangeSlices();
                // Like normal Alt+Tab: start on the previous app, wherever pins put its slice (ADR 0003).
                int start = groups.Count > 1 ? SliceLayout.SliceOf(_slices, groups[1]) : 0;
                if (start < 0 || _sliceWindows[start].Count == 0)
                    start = Math.Max(0, _sliceWindows.FindIndex(w => w.Count > 0));
                _selection = new WheelSelection(_sliceWindows.Select(w => w.Count).ToList(), start);
                Native.GetCursorPos(out _aimOrigin);
                _lastCursor = _aimOrigin;
                Render();
                _backdrop.FadeInOn(_aimOrigin);
                _wheel.ShowCentredOn(_aimOrigin);
                _mouseHook ??= new MouseHook(OnMouseWheel, OnRightDown, OnMiddleDown, OnPendingUpSwallowed); // we're on the UI thread here
                if (Timing.Enabled)
                    // Background priority runs after layout and render work are done: our nearest stand-in for "first frame on screen".
                    _ui.BeginInvoke(DispatcherPriority.Background, new Action(() => { Timing.Stop("open-work"); Timing.Stop("open"); }));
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

            case GestureCommand.CloseWindow:
                CloseShownWindow();
                break;

            case GestureCommand.JumpToLast:
                Close();
                // shortcut: Snapshot also looks up exe paths a quick tap doesn't use (<1 ms); upgrade = look up paths lazily in AppIcons if quick tap ever feels slow.
                var windows = WindowList.Snapshot(_wheel.Handle);
                if (windows.Count > 1) SwitchTo(windows[1].Handle);
                Timing.Stop("jump");
                break;

            case GestureCommand.SwitchToSelected:
                Close();
                var shown = ShownWindow();
                if (shown is not null) SwitchTo(shown.Handle);
                Timing.Stop("switch");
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
            System.Diagnostics.Trace.WriteLine("WeaponWheel: could not save the pin file: " + ex.Message);
            Fail(FailureKind.PinSaveFailed);
        }

        // Unpinning can move apps to other slices: re-arrange, and keep the selection on the same app (and window).
        ArrangeSlices();
        _pinMessage = PinMark.Message(_pins.Pins.ContainsKey(at), at);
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

    // W or middle-click: ask the shown window to close, like clicking its X, and drop it from the wheel at once (#15, ADR 0003).
    // The wheel stays open. If that was the app's last window the app leaves the wheel (a pinned app becomes a faded slot).
    private void CloseShownWindow()
    {
        var shown = ShownWindow();
        if (shown is null || _selection is null) return; // empty or faded slice: nothing to close

        // Posted, not sent: we never wait on the app, so it can still show its "Save changes?" prompt.
        if (!Native.PostMessage(shown.Handle, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero))
        {
            // Likely cause: we run unelevated (ADR 0004), and Windows (UIPI) blocks posting to admin windows such as
            // Task Manager or an admin terminal. The window stays in the wheel, since it didn't close.
            System.Diagnostics.Trace.WriteLine($"WeaponWheel: could not ask the window to close (error {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}).");
            Fail(FailureKind.WindowCloseRefused);
            return;
        }

        // shortcut: the window leaves the wheel as soon as it's asked to close, even if its app then cancels (e.g. Cancel on the save prompt);
        // upgrade = re-check with IsWindow after a short delay if that confuses in use. It's back on the next open either way.
        _groups = _groups
            .Select(g => g.Windows.Contains(shown) ? g with { Windows = g.Windows.Where(w => w != shown).ToList() } : g)
            .Where(g => g.Windows.Count > 0)
            .ToList();

        int slice = _selection.Slice;
        _selection.WindowClosed(); // keeps the index, so the next window slides in (wraps after the last)
        int window = _selection.Window;

        // Re-arrange from the updated apps: a closed app's slice empties or turns faded (pinned), and later apps move up.
        ArrangeSlices();
        if (_sliceWindows[slice].Count == 0)
        {
            // Nothing left here: go to the first slice with windows, as opening does.
            slice = Math.Max(0, _sliceWindows.FindIndex(w => w.Count > 0));
            window = 0;
        }
        if (window >= _sliceWindows[slice].Count) window = 0; // a More slice that turned into a single app
        _selection = new WheelSelection(_sliceWindows.Select(w => w.Count).ToList(), slice);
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
        // Hovering a slice selects it; anywhere else (hub, outside the circle) the mouse is ignored, Tab and scroll still work (#35, ADR 0003).
        var (cx, cy, scale) = _wheel.ScreenPlacement;
        int pick = SliceAim.PickOnWheel(cursor.X - cx, cursor.Y - cy, _selection.Slice,
            WheelGeometry.InnerRadius * scale, WheelGeometry.OuterRadius * scale, SliceLayout.SliceCount);
        if (pick != _selection.Slice && pick < _slices.Count)
        {
            _selection.SelectSlice(pick);
            _pinMessage = null;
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
        var pinned = Enumerable.Range(0, _slices.Count).Select(i => PinMark.Shows(_pins, _slices, i)).ToList();
        _wheel.Render(_slices, _selection?.Slice ?? -1, SlotLabel.CurrentAppSlice(_slices, PinKey, _frontKey), shown, index, count, pinned, _pinMessage);
    }

    // Runs inside the mouse hook once a right- or middle-button up it was waiting for is swallowed.
    // Close() kept the hook alive for it; remove it now, unless the wheel reopened meanwhile (then it's reused)
    // or the other button's up is still pending.
    private void OnPendingUpSwallowed() =>
        _ui.BeginInvoke(() => { if (!_gesture.IsWheelOpen && _mouseHook?.PendingUp != true) RemoveMouseHook(); });

    private void Close()
    {
        _pinMessage = null;
        // Alt released while the right or middle button is still down: keep the hook so it swallows that button up,
        // or the app under the cursor would react to it (context menu, middle-click). OnPendingUpSwallowed removes it after.
        if (_mouseHook?.PendingUp != true) RemoveMouseHook();
        _timer.Stop();
        _wheel.Hide();
        _backdrop.FadeOut(); // no-op after a quick tap (never shown); the fade runs after SwitchTo, not before it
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

    public bool IsPaused => _gesture.IsPaused;

    /// <summary>Tray Pause (#17): the gesture ignores everything, so the hook swallows nothing and Windows keeps Alt+Tab.
    /// An open wheel is closed without switching. Must be called on the UI thread.</summary>
    public void SetPaused(bool paused)
    {
        if (paused == _gesture.IsPaused) return;
        if (paused)
        {
            _gesture.Pause();
            Close();
        }
        else
        {
            _gesture.Resume();
            if (_altDown) _gesture.AltDown(); // Alt held through Resume arms the gesture
        }
    }

    public void Dispose()
    {
        _hook.Dispose();
        RemoveMouseHook();
        _timer.Stop();
        _wheel.Close();
        _backdrop.Close();
    }
}
