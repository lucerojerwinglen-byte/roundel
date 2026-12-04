namespace WeaponWheel.Core;

public enum GestureCommand { None, OpenWheel, StepNext, StepPrevious, JumpToLast, SwitchToSelected, Cancel, CycleNext, CyclePrevious, TogglePin, CloseWindow }

/// <summary>Turns Alt / Tab / Esc key events into wheel commands. Pure logic: no Windows calls,
/// so it can be tested without a keyboard. Times are in milliseconds.</summary>
/// <remarks>
/// Idle → (Alt down) → AltHeld → (Tab) → Pending → (100 ms pass, or a 2nd Tab) → Open.
/// Releasing Alt while Pending is a "quick tap" (jump to last window);
/// releasing while Open switches to whatever is selected.
/// </remarks>
public sealed class AltTabGesture
{
    public const long HoldToOpenMs = 100;

    private enum State { Idle, AltHeld, Pending, Open }

    private State _state = State.Idle;
    private long _firstTabAtMs;
    private bool _paused;

    public bool IsWheelOpen => _state == State.Open;

    /// <summary>True from the first Tab until Alt is released: the caller should swallow Tab/Esc then.</summary>
    public bool IsActive => _state is State.Pending or State.Open;

    public void AltDown()
    {
        if (_paused) return;
        if (_state == State.Idle) _state = State.AltHeld;
    }

    public GestureCommand Tab(long atMs, bool shift)
    {
        if (_paused) return GestureCommand.None;
        switch (_state)
        {
            case State.AltHeld:
                _state = State.Pending;
                _firstTabAtMs = atMs;
                return GestureCommand.None;
            case State.Pending:
                _state = State.Open;
                return GestureCommand.OpenWheel;
            case State.Open:
                return shift ? GestureCommand.StepPrevious : GestureCommand.StepNext;
            default:
                return GestureCommand.None;
        }
    }

    public GestureCommand Tick(long atMs)
    {
        if (!_paused && _state == State.Pending && atMs - _firstTabAtMs >= HoldToOpenMs)
        {
            _state = State.Open;
            return GestureCommand.OpenWheel;
        }
        return GestureCommand.None;
    }

    public GestureCommand AltUp(long atMs)
    {
        if (_paused) return GestureCommand.None;
        var previous = _state;
        _state = State.Idle;
        return previous switch
        {
            State.Pending => GestureCommand.JumpToLast,
            State.Open => GestureCommand.SwitchToSelected,
            _ => GestureCommand.None,
        };
    }

    /// <summary>Q/E or scroll: cycle windows inside the selected slice. Only while the wheel is open.</summary>
    public GestureCommand Cycle(bool next) =>
        !_paused && _state == State.Open ? (next ? GestureCommand.CycleNext : GestureCommand.CyclePrevious) : GestureCommand.None;

    /// <summary>Mouse scroll while the wheel is open steps to the next / previous app, like Tab / Shift+Tab (#35).
    /// Q and E still cycle windows inside the selected app.</summary>
    public GestureCommand Scroll(bool next) =>
        !_paused && _state == State.Open ? (next ? GestureCommand.StepNext : GestureCommand.StepPrevious) : GestureCommand.None;

    public GestureCommand Escape()
    {
        if (!_paused && _state is (State.Open or State.Pending))
        {
            _state = State.AltHeld; // Alt is still physically held down.
            return GestureCommand.Cancel;
        }
        return GestureCommand.None;
    }

    /// <summary>Right-click a slice: pin or unpin it, only while open (#14).</summary>
    public GestureCommand RightClick() => !_paused && _state == State.Open ? GestureCommand.TogglePin : GestureCommand.None;

    /// <summary>W or middle-click: close the centre window, only while open (#15).</summary>
    public GestureCommand CloseKey() => !_paused && _state == State.Open ? GestureCommand.CloseWindow : GestureCommand.None;

    /// <summary>Tray Pause: every input returns None until Resume, so Alt+Tab goes to Windows (#17).
    /// Pausing mid-gesture drops straight to Idle (the caller closes the wheel itself).</summary>
    public bool IsPaused => _paused;

    public void Pause()
    {
        _paused = true;
        _state = State.Idle;
    }

    public void Resume() => _paused = false;
}
