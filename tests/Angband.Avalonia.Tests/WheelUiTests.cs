using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Geometry;
using Angband.Data;
using Angband.Input;
using Avalonia.Headless.XUnit;

namespace Angband.Avalonia.Tests;

/// <summary>AVABand's own: the gamepad's command wheel, in the window.</summary>
public class WheelUiTests
{
    private static (MainWindow Window, MainWindowViewModel Vm) Open()
    {
        MainWindow.ShowCreationOnFirstRun = false;
        var vm = new MainWindowViewModel(DataLoader.Load(DataLoader.DefaultDataDirectory), [], new AppSettings(), save: null);
        vm.UseInput(InputBindings.Defaults(), null, null);
        vm.StartGame(42, "warrior"); // a sling, no spells, no wands
        TestKit.Give(vm);
        var window = new MainWindow { DataContext = vm, Width = 1280, Height = 760 };
        window.Show();
        foreach (var m in vm.Game.Level.Monsters.All.ToList()) vm.Game.Level.Monsters.Remove(m);
        return (window, vm);
    }

    private static WheelSliceRow Slice(MainWindowViewModel vm, string label) => vm.WheelView!.Slices.Single(s => s.Label == label);

    [AvaloniaFact]
    public void TheRightTrigger_OpensTheWheel_TheDPadPoints_AndAChooses()
    {
        var (window, vm) = Open();
        window.HandleGamepadAction(InputAction.CommandWheel);
        Assert.True(vm.IsWheelOpen);
        Assert.Equal("Commands", vm.WheelView!.Title);
        Assert.Equal(8, vm.WheelView.Slices.Count);

        window.HandleGamepadAction(InputAction.MoveSouthEast);          // Gear
        Assert.True(Slice(vm, "Gear").Highlighted);
        Assert.Contains("Gear", vm.LastMessage);
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.Equal("Gear", vm.WheelView!.Title);
        TileRenderingTests.Save(window, "command-wheel");

        window.HandleGamepadAction(InputAction.MoveNorth);              // Wield
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.False(vm.IsWheelOpen);
        Assert.Null(vm.WheelView);
        Assert.True(vm.IsPrompting);                                    // "Wear or wield which item?"
        Assert.False(vm.Game.Player.IsDead);
    }

    [AvaloniaFact]
    public void TheWheelTakesThePad_UntilPutAway()
    {
        var (window, vm) = Open();
        var start = vm.Game.Player.Position;
        var turn = vm.Game.GameTurn;
        window.HandleGamepadAction(InputAction.CommandWheel);
        window.HandleGamepadAction(InputAction.MoveWest);               // points, doesn't walk
        window.HandleGamepadAction(InputAction.Fire);                   // other buttons do nothing while it's up
        Assert.Equal(start, vm.Game.Player.Position);
        Assert.Equal(turn, vm.Game.GameTurn);
        Assert.True(vm.IsWheelOpen);

        window.HandleGamepadAction(InputAction.Confirm);                // Info
        window.HandleGamepadAction(InputAction.Cancel);                 // B: back to the groups...
        Assert.Equal("Commands", vm.WheelView!.Title);
        Assert.True(Slice(vm, "Info").Highlighted);
        window.HandleGamepadAction(InputAction.Cancel);                 // ...and B again puts it away
        Assert.False(vm.IsWheelOpen);

        window.HandleGamepadAction(InputAction.CommandWheel);
        window.HandleGamepadAction(InputAction.CommandWheel);           // the trigger again puts it away too
        Assert.False(vm.IsWheelOpen);
        window.HandleGamepadAction(InputAction.MoveWest);               // and the pad moves you again
        Assert.NotEqual(turn, vm.Game.GameTurn);
    }

    [AvaloniaFact]
    public void HoldPointAndLetGo_Chooses_WithTheRightStickToo()
    {
        var (window, vm) = Open();
        window.HandleGamepadAction(InputAction.CommandWheel);
        window.HandleRightStick(new StickPush(Direction.NorthEast, 0.7, -0.7, Initial: true, Held: TimeSpan.Zero)); // Combat
        Assert.True(Slice(vm, "Combat").Highlighted);
        window.HandleGamepadRelease(InputAction.CommandWheel, MainWindowViewModel.WheelHoldToChoose);
        Assert.Equal("Combat", vm.WheelView!.Title);

        // A quick tap of the trigger leaves the wheel up (so it can be used with the D-pad and A).
        window.HandleRightStick(new StickPush(Direction.SouthWest, -0.7, 0.7, Initial: true, Held: TimeSpan.Zero)); // Look
        window.HandleGamepadRelease(InputAction.CommandWheel, TimeSpan.FromMilliseconds(80));
        Assert.True(vm.IsWheelOpen);
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.False(vm.IsWheelOpen);
        Assert.Equal(CursorMode.Look, vm.CursorMode);
        Assert.False(vm.IsPeeking);                                     // the stick pointed; it didn't look around
    }

    [AvaloniaFact]
    public void CommandsWithNothingToWorkOn_AreDim()
    {
        var (window, vm) = Open();
        window.HandleGamepadAction(InputAction.CommandWheel);
        Assert.False(Slice(vm, "Magic").Available);                     // a warrior: no spells, and no hireling
        Assert.True(Slice(vm, "Combat").Available);
        window.HandleGamepadAction(InputAction.MoveNorth);              // Use
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.False(Slice(vm, "Aim wand").Available);
        Assert.True(Slice(vm, "Quaff").Available);
        Assert.False(vm.WheelCommandAvailable(InputAction.Cast));
        Assert.True(vm.WheelCommandAvailable(InputAction.Fire));

        // Dim still runs, and says why.
        window.HandleGamepadAction(InputAction.MoveSouthEast);          // Aim wand
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.False(vm.IsWheelOpen);
        Assert.Contains("no wand", vm.LastMessage);
    }
}
