using System.Diagnostics;
using Angband.Input;

namespace Angband.Avalonia.ViewModels;

// AVABand's own: the controller rumbles (Angband.Input.RumbleDirector) for blows taken, traps, falls,
// death and the like — while the controller is what's being played with, and not in a replay. Settings →
// Gamepad sets how hard (0 turns it off).
public sealed partial class MainWindowViewModel
{
    private RumbleDirector? _rumble;
    private readonly Stopwatch _rumbleClock = Stopwatch.StartNew();

    /// <summary>The director that buzzes the pad, once there is a pad (null without one).</summary>
    public RumbleDirector? Rumble => _rumble;

    private void UseRumble(IGamepadService? gamepad)
    {
        _rumble?.Detach();
        _rumble = gamepad is null ? null : new RumbleDirector(gamepad.Rumble, () => _rumbleClock.Elapsed)
        {
            Strength = _settings.PadRumble / 100.0,
            Allowed = () => UsingGamepad && !IsReplaying,
        };
        AttachRumble();
    }

    /// <summary>Points the rumble at a freshly started game.</summary>
    private void AttachRumble() => _rumble?.Attach(_game);

    /// <summary>How hard the controller rumbles, 0 (off) to 100.</summary>
    public double PadRumblePercent
    {
        get => _settings.PadRumble;
        set
        {
            var percent = (int)Math.Clamp(Math.Round(value), 0, 100);
            if (percent == _settings.PadRumble) return;
            _settings.PadRumble = percent;
            _saveSettings?.Invoke(_settings);
            if (_rumble is not null) _rumble.Strength = percent / 100.0;
            OnPropertyChanged();
        }
    }

    /// <summary>A buzz at the strength set, to feel it (Settings → Gamepad).</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void TryRumble() => _rumble?.Play(RumbleDirector.Sample);
}
