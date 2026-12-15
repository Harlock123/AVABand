using Angband.Core.Definitions;
using Angband.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Angband.Avalonia.ViewModels;

/// <summary>One slice of the command wheel as drawn.</summary>
public sealed record WheelSliceRow(int Index, string Label, bool IsGroup, bool Available, bool Highlighted);

/// <summary>The command wheel as drawn: the ring showing, its slices and the hint under it.</summary>
public sealed record WheelState(string Title, IReadOnlyList<WheelSliceRow> Slices, string Hint);

// AVABand's own: the gamepad's command wheel (Angband.Input.CommandWheel). The right trigger opens it on
// eight groups; a stick or the D-pad points at one and A opens its ring of commands, where A again runs
// the one pointed at. B goes back a ring, and the trigger again puts it away. Or hold the trigger, point,
// and let go: the slice pointed at is chosen. Commands you can't use now (no wand to aim, no launcher to
// fire) are drawn dim, and still say why when chosen. The layout can be changed on Settings → Gamepad.
public sealed partial class MainWindowViewModel
{
    /// <summary>Held at least this long, the wheel's button chooses the slice pointed at when let go (a quicker tap leaves the wheel up).</summary>
    public static readonly TimeSpan WheelHoldToChoose = TimeSpan.FromMilliseconds(250);

    private CommandWheel? _wheel;
    private InputBindings? _wheelBindings;

    /// <summary>The wheel, laid out as the bindings say (made again when they change).</summary>
    public CommandWheel Wheel
    {
        get
        {
            if (_wheel is null || !ReferenceEquals(_wheelBindings, Bindings))
            {
                _wheel = new CommandWheel(Bindings.WheelLayout());
                _wheelBindings = Bindings;
            }
            return _wheel;
        }
    }

    /// <summary>The wheel is up.</summary>
    [ObservableProperty] private bool _isWheelOpen;

    /// <summary>What the view draws while the wheel is up.</summary>
    [ObservableProperty] private WheelState? _wheelView;

    private void OpenWheel()
    {
        Wheel.Open();
        ShowWheel();
    }

    private void CloseWheel()
    {
        Wheel.Close();
        ShowWheel();
    }

    /// <summary>An action while the wheel is up: point, choose, go back or put it away. Nothing else gets through.</summary>
    private void WheelAction(InputAction action)
    {
        var wheel = Wheel;
        if (action.ToDirection() is { } dir) wheel.Point(dir);
        else if (action.ToRunDirection() is { } runDir) wheel.Point(runDir);
        else
        {
            switch (action)
            {
                case InputAction.Confirm or InputAction.Hold:
                    ChooseOnWheel();
                    return;
                case InputAction.Cancel:
                    wheel.Back();
                    break;
                case InputAction.CommandWheel:
                    wheel.Close();
                    break;
            }
        }
        ShowWheel();
    }

    /// <summary>A stick pointing while the wheel is up.</summary>
    private void PointWheel(Angband.Core.Geometry.Direction direction)
    {
        Wheel.Point(direction);
        ShowWheel();
    }

    /// <summary>A button let go (from the gamepad): the wheel's, held a moment, chooses what it points at.</summary>
    public void ActionReleased(InputAction action, TimeSpan held)
    {
        if (!IsWheelOpen || action != InputAction.CommandWheel || held < WheelHoldToChoose) return;
        if (Wheel.HighlightedSlice is not null) ChooseOnWheel();
    }

    private void ChooseOnWheel()
    {
        var chosen = Wheel.Choose();
        ShowWheel();
        if (chosen is { } action and not InputAction.None) HandleAction(action);
    }

    private void ShowWheel()
    {
        var wheel = Wheel;
        IsWheelOpen = wheel.IsOpen;
        if (!wheel.IsOpen)
        {
            WheelView = null;
            LastMessage = LastMessage.StartsWith("Commands", StringComparison.Ordinal) ? "" : LastMessage;
            return;
        }
        var slices = wheel.Slices.Select((s, i) => new WheelSliceRow(i, s.Label, s.IsGroup, SliceAvailable(s), wheel.Highlighted == i)).ToList();
        string Button(InputAction a) => Bindings.ButtonsFor(a).FirstOrDefault(b => !b.Contains('+')) is { } b ? PadName(b) : "?";
        var hint = $"[{Button(InputAction.Confirm)}] {(wheel.HighlightedSlice?.IsGroup == true ? "open" : "choose")}, " +
                   $"[{Button(InputAction.Cancel)}] {(wheel.OpenGroup is null ? "close" : "back")}";
        var title = wheel.OpenGroup?.Label ?? "Commands";
        WheelView = new WheelState(title, slices, hint);
        RefreshPadLegend(); // (A's word changes with what is pointed at)
        LastMessage = wheel.HighlightedSlice is { } pointed ? $"Commands: {(wheel.OpenGroup is { } g ? g.Label + " → " : "")}{pointed.Label}.  {hint}"
            : $"Commands: point with a stick or the D-pad.  {hint}";
    }

    /// <summary>A group is usable if any command in it is.</summary>
    private bool SliceAvailable(WheelSlice slice) =>
        !slice.IsEmpty && (slice.Ring is { } ring ? ring.Any(SliceAvailable) : WheelCommandAvailable(slice.Action));

    /// <summary>Whether a command has anything to work on now (a wand to aim, a launcher to fire, spells to cast).</summary>
    public bool WheelCommandAvailable(InputAction action)
    {
        bool Any(ItemPromptKind kind) => Candidates(kind).Any();
        return action switch
        {
            InputAction.Quaff => Any(ItemPromptKind.Quaff),
            InputAction.Read => _game.CannotRead() is null && Any(ItemPromptKind.Read),
            InputAction.Eat => Any(ItemPromptKind.Eat),
            InputAction.AimWand => Any(ItemPromptKind.Aim),
            InputAction.UseStaff => Any(ItemPromptKind.UseStaff),
            InputAction.ZapRod => Any(ItemPromptKind.Zap),
            InputAction.Activate => Any(ItemPromptKind.Activate),
            InputAction.UseItem => Any(ItemPromptKind.UseAny),
            InputAction.Wield => Any(ItemPromptKind.Wield),
            InputAction.TakeOff => Any(ItemPromptKind.TakeOff),
            InputAction.Drop => Any(ItemPromptKind.Drop),
            InputAction.Throw => Any(ItemPromptKind.Throw),
            InputAction.Pickup => Any(ItemPromptKind.Pickup),
            InputAction.Inscribe => Any(ItemPromptKind.Inscribe),
            InputAction.Ignore => Any(ItemPromptKind.Ignore),
            InputAction.Refuel => _game.RefillProblem() is null && Any(ItemPromptKind.Refuel),
            InputAction.Fire or InputAction.FireNearest => _game.Player.Inventory.Bow is not null,
            InputAction.Cast or InputAction.Study or InputAction.Browse => _game.PlayerRealm is not null,
            InputAction.Steal => _game.ClassHas(ClassFlags.Steal),
            InputAction.HirelingFollow or InputAction.HirelingHold or InputAction.HirelingAttack => _game.Hireling is not null,
            InputAction.EnterStore => _game.StoreHere is not null,
            _ => true,
        };
    }
}
