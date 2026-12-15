using Angband.Core.Combat;
using Angband.Core.Game;

namespace Angband.Input;

/// <summary>
/// One buzz of a controller's rumble motors: the big low one and the small high one (0..1 each), and how long.
/// </summary>
public readonly record struct RumbleKick(double Low, double High, TimeSpan Length)
{
    /// <summary>How strongly it is felt: its stronger motor.</summary>
    public double Weight => Math.Max(Low, High);
}

/// <summary>
/// AVABand's own: the controller's rumble, as the sound director is the game's sound. It listens to a
/// game's events and buzzes the pad for those worth feeling — a blow taken (harder the more of your hit
/// points it took, and harder still near death), a trap, a fall, death, a unique slain, a critical hit,
/// a level gained, a teleport, a wall dug through. Several in one moment don't stack: a weaker buzz
/// never cuts short a stronger one still running. Pure logic, so it is testable without a controller;
/// the motors are whatever <c>rumble</c> drives (SDL's, in the game).
/// </summary>
public sealed class RumbleDirector(Action<double, double, TimeSpan> rumble, Func<TimeSpan> clock)
{
    private IDisposable? _subscription;
    private TimeSpan _until;
    private double _weight;

    /// <summary>How hard the motors run, 0 (off) to 1.</summary>
    public double Strength { get; set; } = 0.6;

    /// <summary>Whether to rumble now (in the game: while the controller is the thing being played with, and not watching a replay).</summary>
    public Func<bool> Allowed { get; set; } = () => true;

    public void Attach(GameSession game)
    {
        Detach();
        _subscription = game.Events.SubscribeAll(OnEvent);
    }

    public void Detach()
    {
        _subscription?.Dispose();
        _subscription = null;
        _until = TimeSpan.Zero;
    }

    private void OnEvent(IGameEvent e)
    {
        if (Strength > 0 && For(e) is { } kick && Allowed()) Play(kick);
    }

    /// <summary>Buzzes the pad (at <see cref="Strength"/>), unless something stronger is still buzzing.</summary>
    public void Play(RumbleKick kick)
    {
        if (Strength <= 0) return;
        var now = clock();
        if (now < _until && kick.Weight <= _weight) return;
        _until = now + kick.Length;
        _weight = kick.Weight;
        rumble(Math.Clamp(kick.Low * Strength, 0, 1), Math.Clamp(kick.High * Strength, 0, 1), kick.Length);
    }

    /// <summary>A buzz to try the strength with (Settings → Gamepad).</summary>
    public static readonly RumbleKick Sample = new(0.7, 0.5, TimeSpan.FromMilliseconds(300));

    private static RumbleKick Kick(double low, double high, int ms) => new(low, high, TimeSpan.FromMilliseconds(ms));

    /// <summary>The buzz an event gives, or null for none.</summary>
    public static RumbleKick? For(IGameEvent e) => e switch
    {
        PlayerHurtEvent { Damage: > 0 } hurt => Hurt(hurt.Damage, hurt.Hp, hurt.MaxHp),
        PlayerDiedEvent => Kick(1, 1, 900),
        TrapSprungEvent => Kick(0.7, 0.4, 250),
        FellEvent => Kick(0.8, 0.3, 350),
        MonsterKilledEvent { IsUnique: true } => Kick(0.6, 0.6, 450),
        PlayerAttackEvent { Hit: true, Ranged: false, Critical: not CriticalGrade.None } crit => Kick(0, 0.3 + 0.1 * (int)crit.Critical, 70),
        LevelUpEvent => Kick(0.2, 0.5, 250),
        PlayerTeleportedEvent => Kick(0.1, 0.35, 120),
        DigEvent { Done: true } => Kick(0.4, 0.1, 140),
        _ => null,
    };

    /// <summary>A blow taken: the share of the hit points it took sets how hard and how long; below a fifth left, always hard.</summary>
    private static RumbleKick Hurt(int damage, int hp, int maxHp)
    {
        var share = Math.Min(1, damage / (double)Math.Max(1, maxHp));
        var low = Math.Clamp(0.3 + 1.4 * share, 0.3, 1);
        if (hp * 5 <= maxHp) low = Math.Max(low, 0.75);
        var high = Math.Clamp(0.15 + share, 0.15, 0.8);
        return new RumbleKick(low, high, TimeSpan.FromMilliseconds(110 + 500 * share));
    }
}
