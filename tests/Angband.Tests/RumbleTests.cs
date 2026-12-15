using Angband.Core.Combat;
using Angband.Core.Game;
using Angband.Core.Geometry;
using Angband.Input;

namespace Angband.Tests;

/// <summary>AVABand's own: what makes the controller rumble, and how hard.</summary>
public class RumbleTests
{
    private sealed class Motors
    {
        public readonly List<(double Low, double High, TimeSpan Length)> Buzzes = [];
        public TimeSpan Now;
        public RumbleDirector Director(double strength = 1) =>
            new((low, high, length) => Buzzes.Add((low, high, length)), () => Now) { Strength = strength };
    }

    [Fact]
    public void ABlowTaken_RumblesHarderAndLonger_TheMoreItTook()
    {
        var scratch = RumbleDirector.For(new PlayerHurtEvent(2, 98, 100))!.Value;
        var gash = RumbleDirector.For(new PlayerHurtEvent(40, 60, 100))!.Value;
        Assert.True(gash.Low > scratch.Low);
        Assert.True(gash.Length > scratch.Length);
        var nearDeath = RumbleDirector.For(new PlayerHurtEvent(2, 15, 100))!.Value;
        Assert.True(nearDeath.Low >= 0.75);                      // a fifth left or less: always hard
        Assert.Null(RumbleDirector.For(new PlayerHurtEvent(0, 100, 100)));
    }

    [Fact]
    public void OnlyEventsWorthFeeling_Rumble()
    {
        Assert.NotNull(RumbleDirector.For(new PlayerDiedEvent("a kobold", 3)));
        Assert.NotNull(RumbleDirector.For(new TrapSprungEvent(new Loc(1, 1), "trap door")));
        Assert.NotNull(RumbleDirector.For(new MonsterKilledEvent("grip", new Loc(1, 1), 30, IsUnique: true)));
        Assert.Null(RumbleDirector.For(new MonsterKilledEvent("kobold", new Loc(1, 1), 5)));
        Assert.NotNull(RumbleDirector.For(new PlayerAttackEvent(1, true, 20, CriticalGrade.Great)));
        Assert.Null(RumbleDirector.For(new PlayerAttackEvent(1, true, 20, CriticalGrade.Great, Ranged: true)));
        Assert.Null(RumbleDirector.For(new PlayerAttackEvent(1, true, 5, CriticalGrade.None)));
        Assert.Null(RumbleDirector.For(new PlayerMovedEvent(new Loc(1, 1), new Loc(1, 2))));
        Assert.Null(RumbleDirector.For(new MessageEvent("You feel nothing.")));
    }

    [Fact]
    public void AWeakerBuzz_DoesntCutShortAStrongerOne()
    {
        var motors = new Motors();
        var director = motors.Director();
        var strong = new RumbleKick(0.9, 0.5, TimeSpan.FromMilliseconds(300));
        var weak = new RumbleKick(0.3, 0.1, TimeSpan.FromMilliseconds(100));
        director.Play(strong);
        motors.Now = TimeSpan.FromMilliseconds(100);
        director.Play(weak);
        Assert.Single(motors.Buzzes);
        director.Play(RumbleDirector.For(new PlayerDiedEvent("x", 1))!.Value); // stronger: it takes over
        Assert.Equal(2, motors.Buzzes.Count);
        motors.Now = TimeSpan.FromSeconds(5);                    // all over: the weak one plays
        director.Play(weak);
        Assert.Equal(3, motors.Buzzes.Count);
    }

    [Fact]
    public void Strength_ScalesTheMotors_AndZeroTurnsItOff()
    {
        var motors = new Motors();
        motors.Director(strength: 0.5).Play(new RumbleKick(0.8, 0.4, TimeSpan.FromMilliseconds(100)));
        Assert.Equal((0.4, 0.2, TimeSpan.FromMilliseconds(100)), motors.Buzzes.Single());
        motors.Director(strength: 0).Play(RumbleDirector.Sample);
        Assert.Single(motors.Buzzes);
    }
}
