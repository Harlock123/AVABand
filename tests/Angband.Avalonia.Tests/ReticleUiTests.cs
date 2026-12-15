using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Game;
using Angband.Core.Geometry;
using Angband.Core.Monsters;
using Angband.Data;
using Angband.Input;
using Avalonia.Headless.XUnit;

namespace Angband.Avalonia.Tests;

/// <summary>AVABand's own: aiming with the gamepad's right stick.</summary>
public class ReticleUiTests
{
    private static (MainWindow Window, MainWindowViewModel Vm) Open()
    {
        MainWindow.ShowCreationOnFirstRun = false;
        var vm = new MainWindowViewModel(DataLoader.Load(DataLoader.DefaultDataDirectory), [], new AppSettings(), save: null);
        vm.UseInput(InputBindings.Defaults(), null, null);
        vm.StartGame(42, "warrior"); // a sling and iron shots
        TestKit.Give(vm);
        var window = new MainWindow { DataContext = vm, Width = 1280, Height = 760 };
        window.Show();
        foreach (var m in vm.Game.Level.Monsters.All.ToList()) vm.Game.Level.Monsters.Remove(m);
        vm.Game.SetOption(OptionIds.UseOldTarget, false);
        return (window, vm);
    }

    private static bool Shootable(GameSession game, Loc l, int distance) =>
        l.DistanceTo(game.Player.Position) == distance && game.Level.IsEmptyFloor(l)
        && game.Level[l].Has(Angband.Core.World.SquareFlags.Seen)
        && Angband.Core.Combat.ProjectionPath.Projectable(game.Level, game.Player.Position, l, 20);

    private static Monster Jackal(MainWindowViewModel vm, Loc at)
    {
        var game = vm.Game;
        var m = new MonsterSpawner(game.Data).Place(game.Level, game.Rng, game.Data.Monster("jackal")!, at, asleep: true)!;
        m.Hp = m.MaxHp = 10_000;
        game.Scheduler.Add(m);
        game.UpdateView();
        return m;
    }

    /// <summary>A near jackal and a farther one the other way from the player.</summary>
    private static (Monster Near, Monster Far) TwoJackals(MainWindowViewModel vm)
    {
        var game = vm.Game;
        var p = game.Player.Position;
        var spots = game.Level.AllLocs().ToList();
        var (nearAt, farAt) = spots.Where(l => Shootable(game, l, 2))
            .SelectMany(a => spots.Where(b => Shootable(game, b, 5)).Select(b => (a, b)))
            .First(pair => Angle(pair.a - p, pair.b - p) > 120);
        return (Jackal(vm, nearAt), Jackal(vm, farAt));
    }

    private static double Angle(Loc a, Loc b) =>
        Math.Acos(Math.Clamp((a.X * b.X + a.Y * b.Y) / (Math.Sqrt(a.X * a.X + a.Y * a.Y) * Math.Sqrt(b.X * b.X + b.Y * b.Y)), -1, 1)) * 180 / Math.PI;

    /// <summary>A flick of the right stick from <paramref name="from"/> toward <paramref name="to"/>.</summary>
    private static StickPush Flick(Loc from, Loc to)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y, length = Math.Sqrt(dx * dx + dy * dy);
        return new StickPush(DirectionExtensions.FromOffset(Math.Sign(dx), Math.Sign(dy)), dx / length, dy / length, Initial: true, Held: TimeSpan.Zero);
    }

    [AvaloniaFact]
    public void AFlick_PutsTheReticleOnTheMonsterThatWay_AndFireShootsIt()
    {
        var (window, vm) = Open();
        var (near, far) = TwoJackals(vm);
        var shots = new List<MissileFiredEvent>();
        vm.Game.Events.Subscribe<MissileFiredEvent>(shots.Add);

        window.HandleRightStick(Flick(vm.Game.Player.Position, far.Position));
        Assert.True(vm.IsAimingReticle);
        Assert.Equal(far.Position, vm.Cursor);                     // the one the stick points at, not the nearest
        Assert.Contains(far.Position, vm.ShownPath);               // the line of fire, drawn
        Assert.Contains("[X] fire", vm.LastMessage);
        Assert.Contains("[Y] cast", vm.LastMessage);
        TileRenderingTests.Save(window, "reticle");

        window.HandleGamepadAction(InputAction.Fire);
        if (vm.IsPrompting) vm.PromptKey('a');                     // which ammunition, if asked
        var shot = Assert.Single(shots);
        Assert.Contains(far.Position, shot.Path.Concat([shot.Path[^1]]));
        Assert.Same(far, vm.Game.TargetMonster);
        Assert.NotSame(near, vm.Game.TargetMonster);
        Assert.False(vm.Game.AimAtTargetNext);                     // just the once
        Assert.False(vm.IsLooking);
    }

    [AvaloniaFact]
    public void MoreFlicks_JumpBetweenMonsters_AndAHeldStickMovesSquareBySquare()
    {
        var (window, vm) = Open();
        var (near, far) = TwoJackals(vm);
        var player = vm.Game.Player.Position;

        window.HandleRightStick(Flick(player, near.Position));
        Assert.Equal(near.Position, vm.Cursor);
        window.HandleRightStick(Flick(near.Position, far.Position));
        Assert.Equal(far.Position, vm.Cursor);

        // Held, at first nothing more (so a flick held a moment doesn't overshoot), then a square a time.
        var dir = DirectionExtensions.FromOffset(1, 0);
        window.HandleRightStick(new StickPush(dir, 1, 0, Initial: false, Held: MainWindowViewModel.ReticleHoldDelay / 2));
        Assert.Equal(far.Position, vm.Cursor);
        window.HandleRightStick(new StickPush(dir, 1, 0, Initial: false, Held: MainWindowViewModel.ReticleHoldDelay));
        if (vm.Game.Level.InBounds(far.Position + new Loc(1, 0))) Assert.Equal(far.Position + new Loc(1, 0), vm.Cursor);
        Assert.Equal(vm.Cursor, vm.Focus);                         // a free reticle takes the view with it

        // Letting go leaves it up; A targets what's under it, and it's put away.
        vm.RightStickReleased();
        Assert.True(vm.IsAimingReticle);
        window.HandleGamepadAction(InputAction.Cancel);
        Assert.False(vm.IsLooking);
    }

    [AvaloniaFact]
    public void A_TargetsTheMonsterUnderTheReticle()
    {
        var (window, vm) = Open();
        var (_, far) = TwoJackals(vm);
        window.HandleRightStick(Flick(vm.Game.Player.Position, far.Position));
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.Same(far, vm.Game.TargetMonster);
        Assert.False(vm.IsLooking);
    }

    [AvaloniaFact]
    public void WithNothingToAimAt_TheStickLooksAroundAsBefore()
    {
        var (window, vm) = Open();
        window.HandleRightStick(new StickPush(DirectionExtensions.FromOffset(0, -1), 0, -1, Initial: true, Held: TimeSpan.Zero));
        Assert.False(vm.IsLooking);
        Assert.True(vm.IsPeeking);
        vm.RightStickReleased();
        Assert.False(vm.IsPeeking);
    }

    [AvaloniaFact]
    public void AtADirectionPrompt_TheReticleAims_AndAAnswersTowardIt()
    {
        var (window, vm) = Open();
        vm.Game.Player.SkillDevice = 500;
        var (_, far) = TwoJackals(vm);
        var wand = vm.Game.Objects.Create("wand_of_stone_to_mud");
        wand.Charges = 5;
        vm.Game.Knowledge.LearnKind(wand.Kind);
        vm.Game.Player.Inventory.Add(wand);

        for (var i = 0; i < 3 && wand.Charges == 5; i++)
        {
            vm.HandleAction(InputAction.AimWand);
            vm.PromptKey(vm.PromptRows.Single(r => r.Item == wand).Letter[0]);
            Assert.True(vm.IsAwaitingDirection);
            window.HandleRightStick(Flick(vm.Game.Player.Position, far.Position));
            Assert.True(vm.IsAimingReticle);
            Assert.Equal(far.Position, vm.Cursor);
            Assert.Contains("aim here", vm.LastMessage);
            window.HandleGamepadAction(InputAction.Confirm);
            Assert.False(vm.IsLooking);
        }
        Assert.Equal(4, wand.Charges);
        Assert.False(vm.IsAwaitingDirection);

        // B backs out of the reticle to the question, and B again cancels it.
        vm.HandleAction(InputAction.AimWand);
        vm.PromptKey(vm.PromptRows.Single(r => r.Item == wand).Letter[0]);
        window.HandleRightStick(Flick(vm.Game.Player.Position, far.Position));
        window.HandleGamepadAction(InputAction.Cancel);
        Assert.False(vm.IsLooking);
        Assert.True(vm.IsAwaitingDirection);
        Assert.Equal("Direction?", vm.LastMessage);
        window.HandleGamepadAction(InputAction.Cancel);
        Assert.False(vm.IsAwaitingDirection);
    }
}
