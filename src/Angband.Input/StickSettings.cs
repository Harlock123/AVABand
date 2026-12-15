namespace Angband.Input;

/// <summary>
/// AVABand's own: how the controller's sticks feel, as set on the Settings window's Gamepad tab and kept
/// with the bindings. Values outside the ranges the tab offers are brought back into them when loaded.
/// </summary>
public sealed class StickSettings
{
    public const double MinDeadZone = 0.2, MaxDeadZone = 0.8;
    public const int MinDelayMs = 100, MaxDelayMs = 800;
    public const int MinIntervalMs = 40, MaxIntervalMs = 400;

    /// <summary>How far a stick must lean (0..1) before it counts as pointing somewhere.</summary>
    public double DeadZone { get; set; } = GamepadMapper.StickDeadZone;

    /// <summary>A held direction (stick or D-pad) steps again after this long...</summary>
    public int RepeatDelayMs { get; set; } = (int)GamepadMapper.RepeatDelay.TotalMilliseconds;

    /// <summary>...and then every this long.</summary>
    public int RepeatIntervalMs { get; set; } = (int)GamepadMapper.RepeatInterval.TotalMilliseconds;

    /// <summary>How often the held aiming stick moves the reticle, or looks a step further.</summary>
    public int AimIntervalMs { get; set; } = (int)GamepadMapper.PeekInterval.TotalMilliseconds;

    /// <summary>The right stick moves and the left one aims (for left-handed play).</summary>
    public bool SwapSticks { get; set; }

    public TimeSpan RepeatDelay => TimeSpan.FromMilliseconds(RepeatDelayMs);
    public TimeSpan RepeatInterval => TimeSpan.FromMilliseconds(RepeatIntervalMs);
    public TimeSpan AimInterval => TimeSpan.FromMilliseconds(AimIntervalMs);

    /// <summary>A copy with every value inside its range (a hand-edited file may have anything).</summary>
    public StickSettings Normalized() => new()
    {
        DeadZone = double.IsFinite(DeadZone) ? Math.Clamp(DeadZone, MinDeadZone, MaxDeadZone) : GamepadMapper.StickDeadZone,
        RepeatDelayMs = Math.Clamp(RepeatDelayMs, MinDelayMs, MaxDelayMs),
        RepeatIntervalMs = Math.Clamp(RepeatIntervalMs, MinIntervalMs, MaxIntervalMs),
        AimIntervalMs = Math.Clamp(AimIntervalMs, MinIntervalMs, MaxIntervalMs),
        SwapSticks = SwapSticks,
    };
}
