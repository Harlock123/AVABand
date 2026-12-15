using Angband.Core.Definitions;
using Angband.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Angband.Avalonia.ViewModels;

/// <summary>One line of the gamepad's button legend: the buttons (one, or a chord) and what they do now.</summary>
public sealed record PadLegendItem(IReadOnlyList<string> Buttons, string Label, PadStyle Style)
{
    /// <summary>The icons to draw: each button with the family to draw it for.</summary>
    public IReadOnlyList<PadGlyphRef> Glyphs => [.. Buttons.Select(b => new PadGlyphRef(b, Style))];

    /// <summary>For telling one legend from another without comparing the lists by reference.</summary>
    public string Key => $"{Style}:{string.Join("+", Buttons)}:{Label}";
}

/// <summary>One button's icon in the legend.</summary>
public sealed record PadGlyphRef(string Button, PadStyle Style);

// AVABand's own: the gamepad's buttons, named and drawn as on the controller in hand. SDL says which family
// a controller belongs to (Xbox, PlayStation, Nintendo); Settings can choose one instead. While you play with
// a controller, a legend in the corner of the map shows the buttons that matter now and what they do —
// at the command prompt (A's own job changing with where you stand), aiming, on the command wheel, in a
// menu, at a question. It goes when the keyboard or mouse is used, and comes back with the controller.
public sealed partial class MainWindowViewModel
{
    /// <summary>The controller was the last thing used (the legend shows only then).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPadLegendVisible), nameof(HintBannerMargin))]
    private bool _usingGamepad;

    /// <summary>The legend's lines now.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPadLegendVisible), nameof(HintBannerMargin))]
    private IReadOnlyList<PadLegendItem> _padLegend = [];

    /// <summary>The choices for <see cref="PadStyleSetting"/>.</summary>
    public IReadOnlyList<string> PadStyleChoices => AllPadStyleChoices;

    private static readonly IReadOnlyList<string> AllPadStyleChoices =
        ["Auto", nameof(Angband.Input.PadStyle.Xbox), nameof(Angband.Input.PadStyle.PlayStation), nameof(Angband.Input.PadStyle.Nintendo)];

    /// <summary>Whose buttons are shown: "Auto" (the controller in hand) or a family's name.</summary>
    public string PadStyleSetting
    {
        get => AllPadStyleChoices.Contains(_settings.PadButtonStyle) ? _settings.PadButtonStyle : "Auto";
        set
        {
            if (value == PadStyleSetting) return;
            _settings.PadButtonStyle = value;
            _saveSettings?.Invoke(_settings);
            OnPropertyChanged();
            OnPadStyleChanged();
        }
    }

    /// <summary>Whether the legend may show (Settings → Controls).</summary>
    public bool ShowPadLegend
    {
        get => _settings.ShowPadLegend;
        set
        {
            if (value == _settings.ShowPadLegend) return;
            _settings.ShowPadLegend = value;
            _saveSettings?.Invoke(_settings);
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsPadLegendVisible));
            OnPropertyChanged(nameof(HintBannerMargin));
        }
    }

    public bool IsPadLegendVisible => UsingGamepad && ShowPadLegend && PadLegend.Count > 0;

    /// <summary>Where the tip for new players sits: above the button legend while it shows.</summary>
    public global::Avalonia.Thickness HintBannerMargin => IsPadLegendVisible ? new(16, 0, 16, 64) : new(16, 0, 16, 14);

    /// <summary>The family whose names and icons are shown: as chosen in Settings, else the controller's own.</summary>
    public PadStyle PadStyle => Enum.TryParse<PadStyle>(PadStyleSetting, out var chosen) ? chosen : _gamepad?.Style ?? PadStyle.Xbox;

    private PadStyle _shownStyle;

    /// <summary>A button's name as printed on the controller in hand ("A", "Cross", "LB", "L1", "LT + A"...).</summary>
    public string PadName(string button) => PadGlyphs.Name(button, PadStyle);

    /// <summary>Which device was used last: the controller shows its legend, the keyboard or mouse hides it.</summary>
    public void NoteInputDevice(InputDevice device)
    {
        var pad = device == InputDevice.Gamepad;
        if (pad && PadStyle != _shownStyle) OnPadStyleChanged(); // (a different controller picked up)
        if (pad == UsingGamepad) return;
        UsingGamepad = pad;
        RefreshPadLegend();
    }

    /// <summary>Names everywhere follow the family shown.</summary>
    private void OnPadStyleChanged()
    {
        _shownStyle = PadStyle;
        OnPropertyChanged(nameof(PadStyle));
        RefreshBindingRows();
        RefreshPadLegend();
    }

    /// <summary>The stick that aims and points: the right one, or the left if the sticks are swapped.</summary>
    private string AimStickGlyph => Bindings.Sticks.SwapSticks ? PadGlyphs.LeftStickMove : PadGlyphs.RightStickMove;

    partial void OnRevisionChanged(int value) => RefreshPadLegend();
    partial void OnIsWheelOpenChanged(bool value) => RefreshPadLegend();

    /// <summary>Works the legend out afresh for what the game is waiting for now.</summary>
    public void RefreshPadLegend()
    {
        if (!UsingGamepad)
        {
            if (PadLegend.Count > 0) PadLegend = [];
            return;
        }
        var style = PadStyle;
        var items = new List<PadLegendItem>();
        void Add(InputAction action, string label)
        {
            if (Bindings.ButtonsFor(action).FirstOrDefault(b => !b.Contains('+')) is { } button) items.Add(new([button], label, style));
        }
        void AddChord(InputAction action, string label)
        {
            if (Bindings.ButtonsFor(action).FirstOrDefault(b => b.Contains('+')) is { } chord) items.Add(new([.. chord.Split('+')], label, style));
        }
        void Control(string control, string label) => items.Add(new([control], label, style));

        if (IsShowingTitle || _game.Player.IsDead || IsInscribing) { } // (writing: the on-screen keyboard shows its own buttons)
        else if (IsWheelOpen)
        {
            Control(AimStickGlyph, "Point");
            Add(InputAction.Confirm, Wheel.HighlightedSlice?.IsGroup == true ? "Open" : "Choose");
            Add(InputAction.Cancel, Wheel.OpenGroup is null ? "Close" : "Back");
        }
        else if (IsConfirming)
        {
            Add(InputAction.Confirm, "Yes");
            Add(InputAction.Cancel, "No");
        }
        else if (IsAimingReticle && _reticleAnswers)
        {
            Control(AimStickGlyph, "Aim");
            Add(InputAction.Confirm, "Aim here");
            Add(InputAction.Cancel, "Back");
        }
        else if (IsAimingReticle)
        {
            Control(AimStickGlyph, "Aim");
            Add(InputAction.Fire, "Fire");
            Add(InputAction.Cast, "Cast");
            Add(InputAction.Throw, "Throw");
            Add(InputAction.Confirm, "Target");
            if (LookedAt is not null) Add(InputAction.Read, "Recall");
            Add(InputAction.Cancel, "Done");
        }
        else if (IsLooking)
        {
            Control(PadGlyphs.DPad, "Move");
            Add(InputAction.Confirm, "Target");
            if (LookedAt is not null) Add(InputAction.Read, "Recall");
            AddChord(InputAction.ContextMenu, "Menu");
            Add(InputAction.Cancel, "Done");
        }
        else if (IsInStore)
        {
            Control(PadGlyphs.DPad, "Choose");
            Add(InputAction.Confirm, "Buy / sell");
            Add(InputAction.Fire, "Switch");
            Add(InputAction.Cancel, "Leave");
        }
        else if (IsPrompting || IsShowingList)
        {
            Control(PadGlyphs.DPad, "Choose");
            Add(InputAction.Confirm, "Select");
            Add(InputAction.Cancel, "Cancel");
        }
        else if (IsAwaitingDirection)
        {
            Control(PadGlyphs.DPad, "Direction");
            if (PendingSpellDirection is not null || _pendingDirection == DirectionFor.Device) Control(AimStickGlyph, "Aim");
            if (_game.DirectionToTarget() is not null) Add(InputAction.Confirm, "At target");
            Add(InputAction.Cancel, "Cancel");
        }
        else if (IsAtCommandPrompt)
        {
            Add(InputAction.Confirm, ContextActionLabel());
            if (WheelCommandAvailable(InputAction.Fire)) Add(InputAction.Fire, "Fire");
            if (WheelCommandAvailable(InputAction.Cast)) Add(InputAction.Cast, "Cast");
            Add(InputAction.Quaff, "Quaff");
            Add(InputAction.Read, "Read");
            Add(InputAction.CommandWheel, "Commands");
            Control(AimStickGlyph, _game.TargetableMonsters().Any() ? "Aim" : "Look");
            AddChord(InputAction.Run, "Run");
        }

        if (items.Count != PadLegend.Count || !items.Select(i => i.Key).SequenceEqual(PadLegend.Select(i => i.Key))) PadLegend = items;
    }

    /// <summary>What A does at the command prompt here (<see cref="ContextAction"/>).</summary>
    private string ContextActionLabel()
    {
        var p = _game.Player.Position;
        if (_game.StoreHere is not null) return "Enter store";
        if (_game.Level.Has(p, TerrainFlags.DownStair)) return "Go down";
        if (_game.Level.Has(p, TerrainFlags.UpStair)) return "Go up";
        if (_game.Level.Objects.Any(p)) return "Pick up";
        return "Wait";
    }
}
