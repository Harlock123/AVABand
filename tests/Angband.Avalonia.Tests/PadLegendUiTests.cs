using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Geometry;
using Angband.Data;
using Angband.Input;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;

namespace Angband.Avalonia.Tests;

/// <summary>AVABand's own: the gamepad's buttons, named and drawn as on the controller in hand.</summary>
public class PadLegendUiTests
{
    /// <summary>A controller of some family, as SDL would report it.</summary>
    private sealed class FakePad(PadStyle style) : IGamepadService
    {
        public string Status => "Connected: a test pad";
        public PadStyle Style => style;
        public void CaptureNextButton(Action<string> onButton) { }
        public void UseBindings(InputBindings bindings) { }
    }

    private static (MainWindow Window, MainWindowViewModel Vm) Open(PadStyle pad = PadStyle.Xbox, string setting = "Auto")
    {
        MainWindow.ShowCreationOnFirstRun = false;
        var vm = new MainWindowViewModel(DataLoader.Load(DataLoader.DefaultDataDirectory), [], new AppSettings { PadButtonStyle = setting }, save: null);
        vm.UseInput(InputBindings.Defaults(), new FakePad(pad), null);
        vm.StartGame(42, "warrior");
        TestKit.Give(vm);
        var window = new MainWindow { DataContext = vm, Width = 1280, Height = 760 };
        window.Show();
        foreach (var m in vm.Game.Level.Monsters.All.ToList()) vm.Game.Level.Monsters.Remove(m);
        return (window, vm);
    }

    private static PadLegendItem Line(MainWindowViewModel vm, string label) => vm.PadLegend.Single(i => i.Label == label);

    [AvaloniaFact]
    public void TheLegend_ShowsWhilePlayingWithAController_AndGoesWithTheKeyboard()
    {
        var (window, vm) = Open();
        Assert.False(vm.IsPadLegendVisible);                             // the keyboard's until a controller is used

        window.HandleGamepadAction(InputAction.Cancel);                  // (B at the prompt: nothing happens)
        Assert.True(vm.IsPadLegendVisible);
        Assert.Equal(["RightTrigger"], Line(vm, "Commands").Buttons);
        Assert.Equal(["X"], Line(vm, "Fire").Buttons);                    // a warrior with a sling
        Assert.DoesNotContain(vm.PadLegend, i => i.Label == "Cast");      // and no spells
        Assert.Equal(["LeftTrigger", "DPad"], Line(vm, "Run").Buttons);
        Assert.Contains(vm.PadLegend, i => i.Buttons.SequenceEqual(["A"]) && i.Label is "Wait" or "Go down" or "Go up" or "Pick up" or "Enter store");
        TileRenderingTests.Save(window, "pad-legend-xbox");

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.False(vm.IsPadLegendVisible);
    }

    [AvaloniaFact]
    public void A_SaysWhatItWouldDoHere()
    {
        var (window, vm) = Open();
        window.HandleGamepadAction(InputAction.Cancel);
        var game = vm.Game;
        var floor = game.Level.AllLocs().First(l => game.Level.IsEmptyFloor(l) && game.Level.FeatureAt(l).Shop is null
                                                    && !game.Level.Has(l, Angband.Core.Definitions.TerrainFlags.DownStair)
                                                    && !game.Level.Has(l, Angband.Core.Definitions.TerrainFlags.UpStair));
        game.Player.Position = floor;
        vm.Refresh();
        Assert.Equal("Wait", vm.PadLegend.Single(i => i.Buttons.SequenceEqual(["A"])).Label);
        game.Level.Objects.Add(floor, game.Objects.Create("flask_of_oil"));
        vm.Refresh();
        Assert.Equal("Pick up", vm.PadLegend.Single(i => i.Buttons.SequenceEqual(["A"])).Label);
    }

    [AvaloniaFact]
    public void TheLegend_FollowsTheMode()
    {
        var (window, vm) = Open();
        window.HandleGamepadAction(InputAction.CommandWheel);
        Assert.Equal(["Point", "Choose", "Close"], vm.PadLegend.Select(i => i.Label));
        window.HandleGamepadAction(InputAction.MoveNorth);
        Assert.Equal("Open", vm.PadLegend[1].Label);                      // A on a group opens it
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.Equal("Back", vm.PadLegend[2].Label);
        window.HandleGamepadAction(InputAction.MoveNorth);                // Quaff
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.True(vm.IsPrompting);
        Assert.Equal(["Choose", "Select", "Cancel"], vm.PadLegend.Select(i => i.Label));
        window.HandleGamepadAction(InputAction.Cancel);

        var dog = Jackal(vm);
        window.HandleRightStick(new StickPush(Direction.East, 1, 0, Initial: true, Held: TimeSpan.Zero));
        Assert.True(vm.IsAimingReticle);
        Assert.Equal(dog.Position, vm.Cursor);
        Assert.Contains(vm.PadLegend, i => i.Label == "Fire" && i.Buttons.SequenceEqual(["X"]));
        Assert.Contains(vm.PadLegend, i => i.Label == "Target" && i.Buttons.SequenceEqual(["A"]));
    }

    [AvaloniaFact]
    public void APlayStationPad_IsNamedAndDrawnAsOne_InTheLegendHintsAndLists()
    {
        var (window, vm) = Open(PadStyle.PlayStation);
        window.HandleGamepadAction(InputAction.Cancel);
        Assert.Equal(PadStyle.PlayStation, vm.PadStyle);
        Assert.All(vm.PadLegend, i => Assert.Equal(PadStyle.PlayStation, i.Style));
        Assert.Equal("Square", vm.BindingRows.Single(r => r.Action == InputAction.Fire).Button);
        Assert.Equal("L2 + Cross", vm.BindingRows.Single(r => r.Action == InputAction.RepeatCommand).Button);
        TileRenderingTests.Save(window, "pad-legend-playstation");

        Jackal(vm);
        window.HandleRightStick(new StickPush(Direction.East, 1, 0, Initial: true, Held: TimeSpan.Zero));
        Assert.Contains("[Square] fire", vm.LastMessage);
        Assert.Contains("[Cross] target", vm.LastMessage);
    }

    [AvaloniaFact]
    public void Settings_CanChooseAFamily_OrHideTheLegend()
    {
        var (window, vm) = Open(PadStyle.Xbox, setting: "Nintendo");
        window.HandleGamepadAction(InputAction.Cancel);
        Assert.Equal(PadStyle.Nintendo, vm.PadStyle);                     // chosen, over the pad's own
        Assert.Equal("Y", vm.BindingRows.Single(r => r.Action == InputAction.Fire).Button); // X's place is Y on a Nintendo pad
        TileRenderingTests.Save(window, "pad-legend-nintendo");

        vm.PadStyleSetting = "Auto";
        Assert.Equal(PadStyle.Xbox, vm.PadStyle);
        Assert.Equal("X", vm.BindingRows.Single(r => r.Action == InputAction.Fire).Button);

        vm.ShowPadLegend = false;
        Assert.False(vm.IsPadLegendVisible);
    }

    private static Angband.Core.Monsters.Monster Jackal(MainWindowViewModel vm)
    {
        var game = vm.Game;
        var p = game.Player.Position;
        var at = game.Level.AllLocs().First(l => l.DistanceTo(p) is >= 2 and <= 4 && l.X > p.X && Math.Abs(l.Y - p.Y) <= 1
                                                 && game.Level.IsEmptyFloor(l) && game.Level[l].Has(Angband.Core.World.SquareFlags.Seen)
                                                 && Angband.Core.Combat.ProjectionPath.Projectable(game.Level, p, l, 20));
        var m = new Angband.Core.Monsters.MonsterSpawner(game.Data).Place(game.Level, game.Rng, game.Data.Monster("jackal")!, at, asleep: true)!;
        game.Scheduler.Add(m);
        game.UpdateView();
        return m;
    }
}
