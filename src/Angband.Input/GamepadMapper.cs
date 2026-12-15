using Angband.Core.Geometry;

namespace Angband.Input;

/// <summary>
/// Turns raw gamepad state (button presses, stick and trigger positions, time) into actions:
/// the D-pad and left stick give eight-way movement with hold-to-repeat, triggers act as buttons,
/// and other buttons fire their bound action once per press. A button used in a chord binding
/// (<c>LeftTrigger+A</c>, <c>LeftTrigger+DPad</c>) is a shift: held with another button it gives
/// the chord's action, held with a direction it runs, and pressed alone it fires its own action
/// when released. Pure logic, so it is testable
/// without hardware; <see cref="SdlGamepadProvider"/> feeds it from SDL.
/// </summary>
public sealed class GamepadMapper(InputBindings bindings)
{
    /// <summary>Stick deflection (0..1) needed to count as a direction, unless the player sets their own (<see cref="StickSettings"/>; so for the repeats too).</summary>
    public const double StickDeadZone = 0.5;
    /// <summary>Trigger pull (0..1) that counts as a press.</summary>
    public const double TriggerThreshold = 0.5;
    public static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(320);
    public static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(140);
    /// <summary>
    /// How long a run waits for a second D-pad button, so pressing two a moment apart runs
    /// diagonally rather than straight first.
    /// </summary>
    public static readonly TimeSpan RunGrace = TimeSpan.FromMilliseconds(60);

    private readonly HashSet<string> _held = [];
    private double _stickX, _stickY;
    private Direction? _heldDirection;
    private TimeSpan _nextRepeat;
    /// <summary>Whether the shift button now held has been used in a chord (so its own action is skipped).</summary>
    private bool _chordUsed;
    /// <summary>When a run waiting out <see cref="RunGrace"/> starts (null: none waiting).</summary>
    private TimeSpan? _runAt;

    /// <summary>The key of a binding for a shift button held with a direction.</summary>
    public const string DirectionChord = "DPad";

    public InputBindings Bindings { get; set; } = bindings;

    public event Action<InputAction>? ActionTriggered;

    /// <summary>
    /// A button's action let go, with how long it was held (not for movement, nor a shift button or
    /// chord): hold a button, point, let go (the command wheel's quick way).
    /// </summary>
    public event Action<InputAction, TimeSpan>? ActionReleased;

    private readonly Dictionary<string, TimeSpan> _pressedAt = new(StringComparer.Ordinal);

    /// <summary>
    /// When set, the next button (or chord) pressed is reported here instead of acting (for rebinding),
    /// then cleared: one button, once it is let go, or two, the first held while the second is pressed
    /// (<c>LeftTrigger+A</c>). Buttons already held when it is set don't count.
    /// </summary>
    public Action<string>? CaptureNextButton
    {
        get => _capture;
        set
        {
            _capture = value;
            _captured.Clear();
        }
    }

    private Action<string>? _capture;
    /// <summary>Buttons pressed since the capture began, in order.</summary>
    private readonly List<string> _captured = [];
    /// <summary>Buttons caught by a capture, still held: their release does nothing.</summary>
    private readonly HashSet<string> _swallowed = [];

    private void Captured(string chord)
    {
        var report = _capture!;
        _swallowed.UnionWith(_captured.Where(_held.Contains));
        _capture = null;
        _captured.Clear();
        report(chord);
    }

    public void ButtonDown(string button, TimeSpan now)
    {
        if (!_held.Add(button)) return;
        _pressedAt[button] = now;
        if (_capture is not null)
        {
            _captured.Add(button);
            if (_captured.Count == 2) Captured(_captured[0] + "+" + _captured[1]);
            return;
        }
        if (IsMovementButton(button))
        {
            UpdateDirection(now);
            return;
        }
        if (HeldShift(except: button) is { } shift && Bindings.ForButton(shift + "+" + button) is var chord and not InputAction.None)
        {
            _chordUsed = true;
            ActionTriggered?.Invoke(chord);
            return;
        }
        if (IsShift(button))
        {
            _chordUsed = false; // its own action waits for the release
            return;
        }
        if (Bindings.ForButton(button) is var action and not InputAction.None) ActionTriggered?.Invoke(action);
    }

    public void ButtonUp(string button, TimeSpan now)
    {
        if (!_held.Remove(button)) return;
        var held = _pressedAt.Remove(button, out var at) ? now - at : TimeSpan.Zero;
        if (_capture is not null)
        {
            if (_captured.Count == 1 && _captured[0] == button) Captured(button);
            return; // (one held from before the capture began: its release does nothing either)
        }
        if (_swallowed.Remove(button))
        {
            if (IsMovementButton(button)) UpdateDirection(now);
            return;
        }
        if (IsMovementButton(button)) UpdateDirection(now);
        else if (IsShift(button))
        {
            if (!_chordUsed && Bindings.ForButton(button) is var action and not InputAction.None) ActionTriggered?.Invoke(action);
        }
        else if (Bindings.ForButton(button) is var released and not InputAction.None) ActionReleased?.Invoke(released, held);
    }

    /// <summary>A button some chord binding starts with.</summary>
    private bool IsShift(string button)
    {
        var prefix = button + "+";
        return Bindings.Buttons.Keys.Any(k => k.StartsWith(prefix, StringComparison.Ordinal));
    }

    private string? HeldShift(string? except = null) => _held.FirstOrDefault(b => b != except && IsShift(b));

    /// <summary>How the sticks feel (from the bindings).</summary>
    private StickSettings Sticks => Bindings.Sticks;

    /// <summary>Left stick position, each axis -1..1 (y down is positive, as SDL reports it): it moves, or aims if the sticks are swapped.</summary>
    public void LeftStick(double x, double y, TimeSpan now)
    {
        if (Sticks.SwapSticks) AimStick(x, y, now);
        else MoveStick(x, y, now);
    }

    /// <summary>Right stick position: it aims (or looks), or moves if the sticks are swapped.</summary>
    public void RightStick(double x, double y, TimeSpan now)
    {
        if (Sticks.SwapSticks) MoveStick(x, y, now);
        else AimStick(x, y, now);
    }

    private void MoveStick(double x, double y, TimeSpan now)
    {
        (_stickX, _stickY) = (x, y);
        UpdateDirection(now);
    }

    /// <summary>A trigger's pull, 0..1; crossing the threshold presses or releases it like a button.</summary>
    public void Trigger(string name, double value, TimeSpan now)
    {
        var pressed = _held.Contains(name);
        if (value >= TriggerThreshold && !pressed) ButtonDown(name, now);
        else if (value < TriggerThreshold * 0.6 && pressed) ButtonUp(name, now); // hysteresis
    }

    /// <summary>Call regularly (e.g. every frame) so held directions repeat.</summary>
    public void Tick(TimeSpan now)
    {
        if (_peekDirection is { } look && now >= _nextPeek)
        {
            _nextPeek = now + Sticks.AimInterval;
            RepeatRightStick(look, now);
        }
        if (_runAt is { } runAt && now >= runAt)
        {
            // The grace is over: run whichever way is held now (let go by now, and it's off).
            _runAt = null;
            if (CurrentDirection() is { } runDir) ActionTriggered?.Invoke(InputActions.RunFromDirection(runDir));
            return;
        }
        if (_heldDirection is not { } dir || now < _nextRepeat) return;
        _nextRepeat = now + Sticks.RepeatInterval;
        ActionTriggered?.Invoke(InputActions.FromDirection(dir));
    }

    /// <summary>The direction currently held (D-pad takes priority over the stick).</summary>
    public Direction? CurrentDirection()
    {
        int dx = 0, dy = 0;
        foreach (var button in _held)
        {
            switch (Bindings.ForButton(button))
            {
                case InputAction.MoveNorth: dy--; break;
                case InputAction.MoveSouth: dy++; break;
                case InputAction.MoveWest: dx--; break;
                case InputAction.MoveEast: dx++; break;
            }
        }
        if (dx == 0 && dy == 0) return StickDirection(_stickX, _stickY, Sticks.DeadZone);
        return DirectionExtensions.FromOffset(dx, dy);
    }

    /// <summary>A stick's direction, snapped to one of eight 45-degree sectors; null inside the dead zone.</summary>
    public static Direction? StickDirection(double x, double y, double deadZone = StickDeadZone)
    {
        if (Math.Sqrt(x * x + y * y) < deadZone) return null;
        var sector = (int)Math.Round(Math.Atan2(y, x) / (Math.PI / 4));
        var (dx, dy) = (((sector % 8) + 8) % 8) switch
        {
            0 => (1, 0), 1 => (1, 1), 2 => (0, 1), 3 => (-1, 1),
            4 => (-1, 0), 5 => (-1, -1), 6 => (0, -1), _ => (1, -1),
        };
        return DirectionExtensions.FromOffset(dx, dy);
    }

    // --- The right stick looks around the map, or aims (AVABand's own) ---------------------------

    /// <summary>How often a held right stick reports again (a step of looking around, or of the reticle).</summary>
    public static readonly TimeSpan PeekInterval = TimeSpan.FromMilliseconds(110);

    private Direction? _peekDirection;
    private TimeSpan _nextPeek;
    private TimeSpan _pushedAt;
    private double _rightX, _rightY;

    /// <summary>
    /// The right stick pushed one of eight ways: first as it leaves the dead zone or turns to a new
    /// way (<see cref="StickPush.Initial"/>, a flick), then again every <see cref="PeekInterval"/>
    /// while it is held. What it does (look around, or move the aiming reticle) is the game's choice.
    /// </summary>
    public event Action<StickPush>? RightStickPushed;

    /// <summary>The right stick was let go.</summary>
    public event Action? RightStickReleased;

    private void AimStick(double x, double y, TimeSpan now)
    {
        (_rightX, _rightY) = (x, y);
        var dir = StickDirection(x, y, Sticks.DeadZone);
        if (dir == _peekDirection) return;
        var was = _peekDirection;
        _peekDirection = dir;
        if (dir is { } d)
        {
            _pushedAt = now;
            _nextPeek = now + Sticks.AimInterval;
            RightStickPushed?.Invoke(new StickPush(d, x, y, Initial: true, Held: TimeSpan.Zero));
        }
        else if (was is not null) RightStickReleased?.Invoke();
    }

    private void RepeatRightStick(Direction look, TimeSpan now) =>
        RightStickPushed?.Invoke(new StickPush(look, _rightX, _rightY, Initial: false, Held: now - _pushedAt));

    private bool IsMovementButton(string button) =>
        Bindings.ForButton(button) is InputAction.MoveNorth or InputAction.MoveSouth or InputAction.MoveEast or InputAction.MoveWest;

    private void UpdateDirection(TimeSpan now)
    {
        var dir = CurrentDirection();
        if (dir == _heldDirection) return;
        _heldDirection = dir;
        if (dir is null) return;
        if (HeldShift() is { } shift && Bindings.ForButton(shift + "+" + DirectionChord) == InputAction.Run)
        {
            // Shift and a direction: run, once (the run goes on by itself), after a moment's grace
            // for a second D-pad button; a change of direction meanwhile doesn't restart the wait.
            _chordUsed = true;
            _runAt ??= now + RunGrace;
            _nextRepeat = TimeSpan.MaxValue;
            return;
        }
        if (dir is not { } d) return;
        ActionTriggered?.Invoke(InputActions.FromDirection(d));
        _nextRepeat = now + Sticks.RepeatDelay;
    }
}
