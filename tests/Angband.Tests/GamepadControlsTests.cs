using Angband.Core.Geometry;
using Angband.Input;

namespace Angband.Tests;

/// <summary>AVABand's own: rebinding chords, the sticks' settings and the wheel's own layout.</summary>
public class GamepadControlsTests
{
    private static readonly TimeSpan T0 = TimeSpan.Zero;
    private static readonly TimeSpan Ms = TimeSpan.FromMilliseconds(1);

    private static (GamepadMapper Mapper, List<InputAction> Actions, List<InputAction> Released) Pad(InputBindings? bindings = null)
    {
        var mapper = new GamepadMapper(bindings ?? InputBindings.Defaults());
        var actions = new List<InputAction>();
        var released = new List<InputAction>();
        mapper.ActionTriggered += actions.Add;
        mapper.ActionReleased += (a, _) => released.Add(a);
        return (mapper, actions, released);
    }

    [Fact]
    public void Capture_CatchesAChord_FirstHeldWhileTheSecondIsPressed()
    {
        var (pad, actions, released) = Pad();
        string? caught = null;
        pad.CaptureNextButton = b => caught = b;
        pad.ButtonDown("LeftShoulder", T0);
        pad.ButtonDown("B", T0 + Ms);
        Assert.Equal("LeftShoulder+B", caught);
        pad.ButtonUp("B", T0 + 2 * Ms);              // the chord's buttons let go: nothing happens
        pad.ButtonUp("LeftShoulder", T0 + 3 * Ms);
        Assert.Empty(actions);
        Assert.Empty(released);
        pad.ButtonDown("B", T0 + 4 * Ms);            // and then it's over
        Assert.Equal([InputAction.Cancel], actions);
    }

    [Fact]
    public void Capture_IgnoresAButtonHeldFromBefore()
    {
        var (pad, actions, released) = Pad();
        pad.ButtonDown("A", T0);                     // A pressed "Button..." on the Controls tab
        string? caught = null;
        pad.CaptureNextButton = b => caught = b;
        pad.ButtonUp("A", T0 + Ms);
        Assert.Null(caught);
        Assert.Empty(released);
        pad.ButtonDown("X", T0 + 2 * Ms);
        pad.ButtonUp("X", T0 + 3 * Ms);
        Assert.Equal("X", caught);
        Assert.Equal([InputAction.Confirm], actions);
    }

    [Fact]
    public void ChordToBind_KeepsTheDPadForRunning()
    {
        Assert.Equal("Y", InputBindings.ChordToBind("Y", InputAction.Cast));
        Assert.Equal("LeftShoulder+A", InputBindings.ChordToBind("LeftShoulder+A", InputAction.Eat));
        Assert.Equal("RightShoulder+DPad", InputBindings.ChordToBind("RightShoulder+DPadLeft", InputAction.Run));
        Assert.Null(InputBindings.ChordToBind("RightShoulder+DPadLeft", InputAction.Eat));
        Assert.Null(InputBindings.ChordToBind("", InputAction.Eat));
    }

    [Fact]
    public void ABoundChord_Works_AndMakesItsFirstButtonAShift()
    {
        var bindings = InputBindings.Defaults();
        bindings.BindButton("LeftShoulder+A", InputAction.Eat);
        var (pad, actions, _) = Pad(bindings);
        pad.ButtonDown("LeftShoulder", T0);
        pad.ButtonDown("A", T0 + Ms);
        Assert.Equal([InputAction.Eat], actions);
        pad.ButtonUp("A", T0 + 2 * Ms);
        pad.ButtonUp("LeftShoulder", T0 + 3 * Ms);
        Assert.Equal([InputAction.Eat], actions);    // (its own quaff skipped: it was used)
        pad.ButtonDown("LeftShoulder", T0 + 4 * Ms);
        pad.ButtonUp("LeftShoulder", T0 + 5 * Ms);
        Assert.Equal([InputAction.Eat, InputAction.Quaff], actions);
    }

    [Fact]
    public void TheDeadZone_IsThePlayers()
    {
        var bindings = InputBindings.Defaults();
        var (pad, actions, _) = Pad(bindings);
        pad.LeftStick(0.35, 0, T0);
        Assert.Empty(actions);                       // under the usual half
        pad.LeftStick(0, 0, T0 + Ms);
        bindings.Sticks.DeadZone = 0.3;
        pad.LeftStick(0.35, 0, T0 + 2 * Ms);
        Assert.Equal([InputAction.MoveEast], actions);
    }

    [Fact]
    public void TheRepeats_AreThePlayers()
    {
        var bindings = InputBindings.Defaults();
        bindings.Sticks.RepeatDelayMs = 500;
        bindings.Sticks.RepeatIntervalMs = 100;
        var (pad, actions, _) = Pad(bindings);
        pad.ButtonDown("DPadUp", T0);
        pad.Tick(T0 + TimeSpan.FromMilliseconds(400));
        Assert.Single(actions);
        pad.Tick(T0 + TimeSpan.FromMilliseconds(500));
        pad.Tick(T0 + TimeSpan.FromMilliseconds(550));
        pad.Tick(T0 + TimeSpan.FromMilliseconds(600));
        Assert.Equal(3, actions.Count);
    }

    [Fact]
    public void SwappedSticks_MoveWithTheRight_AndAimWithTheLeft()
    {
        var bindings = InputBindings.Defaults();
        bindings.Sticks.SwapSticks = true;
        bindings.Sticks.AimIntervalMs = 200;
        var (pad, actions, _) = Pad(bindings);
        var pushes = new List<StickPush>();
        pad.RightStickPushed += pushes.Add;
        pad.RightStick(0, -0.9, T0);
        Assert.Equal([InputAction.MoveNorth], actions);
        Assert.Empty(pushes);
        pad.LeftStick(0.9, 0, T0);
        Assert.Equal(Direction.East, Assert.Single(pushes).Direction);
        pad.Tick(T0 + GamepadMapper.PeekInterval);   // the player's own (slower) aiming
        Assert.Single(pushes);
        pad.Tick(T0 + TimeSpan.FromMilliseconds(200));
        Assert.Equal(2, pushes.Count);
    }

    [Fact]
    public void StickSettings_AreKeptInRange_AndOldBindingsGetTheUsual()
    {
        var wild = new StickSettings { DeadZone = 3, RepeatDelayMs = 1, RepeatIntervalMs = 99999, AimIntervalMs = -4, SwapSticks = true }.Normalized();
        Assert.Equal(StickSettings.MaxDeadZone, wild.DeadZone);
        Assert.Equal(StickSettings.MinDelayMs, wild.RepeatDelayMs);
        Assert.Equal(StickSettings.MaxIntervalMs, wild.RepeatIntervalMs);
        Assert.Equal(StickSettings.MinIntervalMs, wild.AimIntervalMs);
        Assert.True(wild.SwapSticks);

        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var file = Path.Combine(dir.FullName, "bindings.json");
            File.WriteAllText(file, """{ "Keys": { "Up": "MoveNorth" }, "Buttons": { "A": "Confirm" } }"""); // from before the sticks
            var old = InputBindings.Load(file);
            Assert.Equal(GamepadMapper.StickDeadZone, old.Sticks.DeadZone);
            Assert.False(old.Sticks.SwapSticks);

            old.Sticks.SwapSticks = true;
            old.Sticks.RepeatDelayMs = 260;
            old.Wheel = [.. CommandWheel.WithCommand(old.WheelLayout(), 0, 7, InputAction.Inspect)];
            old.Save(file);
            var again = InputBindings.Load(file);
            Assert.True(again.Sticks.SwapSticks);
            Assert.Equal(260, again.Sticks.RepeatDelayMs);
            Assert.Equal(InputAction.Inspect, again.WheelLayout()[0].Ring![7].Action);
        }
        finally { dir.Delete(recursive: true); }
    }

    [Fact]
    public void WheelEditing_PutsACommandOnAWay_LeavingGapsThatCantBePointedAt()
    {
        var layout = CommandWheel.DefaultLayout();
        var magic = 2;                                // six commands: Cast ... Hireling: attack
        Assert.Equal(6, layout[magic].Ring!.Count);

        var edited = CommandWheel.WithCommand(layout, magic, 7, InputAction.Inspect);
        var ring = edited[magic].Ring!;
        Assert.Equal(8, ring.Count);
        Assert.True(ring[6].IsEmpty);
        Assert.Equal(new WheelSlice("Inspect", InputAction.Inspect), ring[7]);
        Assert.Equal(layout[0], edited[0]);           // other groups as they were
        Assert.Equal(6, layout[magic].Ring!.Count);   // and the old layout untouched

        var wheel = new CommandWheel(edited);
        wheel.Open();
        wheel.Point(Direction.East);                  // Magic
        wheel.Choose();
        wheel.Point(Direction.West);                  // the gap
        Assert.Null(wheel.Highlighted);
        wheel.Point(Direction.NorthWest);
        Assert.Equal(InputAction.Inspect, wheel.Choose());

        var trimmed = CommandWheel.WithCommand(edited, magic, 7, InputAction.None);
        Assert.Equal(6, trimmed[magic].Ring!.Count);  // gaps at the end go

        var renamed = CommandWheel.WithGroupName(edited, magic, "  Spells ");
        Assert.Equal("Spells", renamed[magic].Label);
        Assert.Same(edited, CommandWheel.WithGroupName(edited, magic, "   "));
    }
}
