using System.Collections.ObjectModel;
using Angband.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Angband.Avalonia.ViewModels;

/// <summary>A command the wheel editor offers (or none, for a gap).</summary>
public sealed record WheelCommandChoice(InputAction Action, string Label)
{
    public override string ToString() => Label;
}

/// <summary>One way of a group's ring in the wheel editor, and the command on it.</summary>
public sealed partial class WheelSlotRow(int way, string wayName, WheelCommandChoice choice, Action<WheelSlotRow> changed) : ObservableObject
{
    public int Way { get; } = way;
    public string WayName { get; } = wayName;
    [ObservableProperty] private WheelCommandChoice _choice = choice;
    partial void OnChoiceChanged(WheelCommandChoice value) => changed(this);
}

// AVABand's own: the Settings window's Gamepad tab — how the sticks feel, and the command wheel laid out
// as the player likes (which command each way of each group's ring gives, and the groups' names).
// Both are kept with the bindings (bindings.json) and take effect at once.
public sealed partial class MainWindowViewModel
{
    /// <summary>Set while the tab's values are being filled in from the bindings (so nothing is saved back).</summary>
    private bool _fillingPadControls;

    [ObservableProperty] private double _stickDeadZonePercent = GamepadMapper.StickDeadZone * 100;
    [ObservableProperty] private double _stickRepeatDelayMs = GamepadMapper.RepeatDelay.TotalMilliseconds;
    [ObservableProperty] private double _stickRepeatIntervalMs = GamepadMapper.RepeatInterval.TotalMilliseconds;
    [ObservableProperty] private double _stickAimIntervalMs = GamepadMapper.PeekInterval.TotalMilliseconds;
    [ObservableProperty] private bool _swapSticks;

    partial void OnStickDeadZonePercentChanged(double value) => ChangeSticks(s => s.DeadZone = Math.Round(value) / 100.0);
    partial void OnStickRepeatDelayMsChanged(double value) => ChangeSticks(s => s.RepeatDelayMs = (int)Math.Round(value));
    partial void OnStickRepeatIntervalMsChanged(double value) => ChangeSticks(s => s.RepeatIntervalMs = (int)Math.Round(value));
    partial void OnStickAimIntervalMsChanged(double value) => ChangeSticks(s => s.AimIntervalMs = (int)Math.Round(value));
    partial void OnSwapSticksChanged(bool value)
    {
        ChangeSticks(s => s.SwapSticks = value);
        RefreshPadLegend(); // (the legend names the sticks)
    }

    private void ChangeSticks(Action<StickSettings> change)
    {
        if (_fillingPadControls) return;
        change(Bindings.Sticks);
        Bindings.Sticks = Bindings.Sticks.Normalized();
        _saveBindings?.Invoke(Bindings);
    }

    [RelayCommand]
    private void ResetSticks()
    {
        Bindings.Sticks = new StickSettings();
        _saveBindings?.Invoke(Bindings);
        RefreshPadControls();
    }

    // --- The wheel editor ---------------------------------------------------------------------------

    private static readonly string[] WayNames = ["Up", "Up-right", "Right", "Down-right", "Down", "Down-left", "Left", "Up-left"];

    /// <summary>The commands a way of the wheel can give: all but moving, running, yes/no and the wheel itself.</summary>
    public IReadOnlyList<WheelCommandChoice> WheelCommandChoices { get; } =
    [
        new(InputAction.None, "(nothing)"),
        .. Enum.GetValues<InputAction>()
            .Where(a => a is not (InputAction.None or InputAction.Confirm or InputAction.Cancel or InputAction.CommandWheel)
                        && a.ToDirection() is null && a.ToRunDirection() is null)
            .Select(a => new WheelCommandChoice(a, a.Label()))
            .OrderBy(c => c.Label, StringComparer.CurrentCulture),
    ];

    public ObservableCollection<string> WheelGroupNames { get; } = [];
    public ObservableCollection<WheelSlotRow> WheelSlotRows { get; } = [];

    /// <summary>The group being laid out (an index into the wheel's groups).</summary>
    [ObservableProperty] private int _wheelEditGroup;
    [ObservableProperty] private string _wheelEditGroupName = "";

    partial void OnWheelEditGroupChanged(int value)
    {
        if (!_fillingPadControls) FillWheelGroup();
    }

    partial void OnWheelEditGroupNameChanged(string value)
    {
        if (_fillingPadControls || WheelEditGroup < 0) return;
        var layout = CommandWheel.WithGroupName(Bindings.WheelLayout(), WheelEditGroup, value);
        if (ReferenceEquals(layout, Bindings.WheelLayout()) || layout[WheelEditGroup].Label == Bindings.WheelLayout()[WheelEditGroup].Label) return;
        UseWheelLayout(layout);
        var group = WheelEditGroup;
        _fillingPadControls = true;
        WheelGroupNames[group] = layout[group].Label; // (which unchooses the drop-down's entry: choose it again)
        WheelEditGroup = group;
        OnPropertyChanged(nameof(WheelEditGroup));
        _fillingPadControls = false;
    }

    private void SlotChanged(WheelSlotRow row)
    {
        if (_fillingPadControls) return;
        UseWheelLayout(CommandWheel.WithCommand(Bindings.WheelLayout(), WheelEditGroup, row.Way, row.Choice.Action));
    }

    private void UseWheelLayout(IReadOnlyList<WheelSlice> layout)
    {
        Bindings.Wheel = [.. layout];
        _wheel = null; // (laid out again next time it opens)
        _saveBindings?.Invoke(Bindings);
    }

    [RelayCommand]
    private void ResetWheel()
    {
        Bindings.Wheel = null;
        _wheel = null;
        _saveBindings?.Invoke(Bindings);
        RefreshPadControls();
    }

    /// <summary>Fills the Gamepad tab in from the bindings (when they're loaded or replaced).</summary>
    public void RefreshPadControls()
    {
        _fillingPadControls = true;
        var sticks = Bindings.Sticks;
        StickDeadZonePercent = Math.Round(sticks.DeadZone * 100);
        StickRepeatDelayMs = sticks.RepeatDelayMs;
        StickRepeatIntervalMs = sticks.RepeatIntervalMs;
        StickAimIntervalMs = sticks.AimIntervalMs;
        SwapSticks = sticks.SwapSticks;
        var groups = Bindings.WheelLayout();
        WheelGroupNames.Clear();
        foreach (var g in groups) WheelGroupNames.Add(g.Label);
        WheelEditGroup = Math.Clamp(WheelEditGroup, 0, groups.Count - 1);
        _fillingPadControls = false;
        FillWheelGroup();
    }

    private void FillWheelGroup()
    {
        var groups = Bindings.WheelLayout();
        if (WheelEditGroup < 0 || WheelEditGroup >= groups.Count) return;
        _fillingPadControls = true;
        var group = groups[WheelEditGroup];
        WheelEditGroupName = group.Label;
        WheelSlotRows.Clear();
        var ring = group.Ring ?? [];
        for (var way = 0; way < CommandWheel.SlicesPerRing; way++)
        {
            var action = way < ring.Count ? ring[way].Action : InputAction.None;
            var choice = WheelCommandChoices.FirstOrDefault(c => c.Action == action) ?? WheelCommandChoices[0];
            WheelSlotRows.Add(new WheelSlotRow(way, WayNames[way], choice, SlotChanged));
        }
        _fillingPadControls = false;
    }
}
