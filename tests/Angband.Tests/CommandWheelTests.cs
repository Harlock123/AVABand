using Angband.Core.Geometry;
using Angband.Input;

namespace Angband.Tests;

/// <summary>AVABand's own: the gamepad's command wheel (its logic; the window is in the UI tests).</summary>
public class CommandWheelTests
{
    [Fact]
    public void TheDefaultLayout_IsEightGroupsOfAtMostEight_EachCommandOnce()
    {
        var groups = CommandWheel.DefaultLayout();
        Assert.Equal(CommandWheel.SlicesPerRing, groups.Count);
        Assert.All(groups, g =>
        {
            Assert.True(g.IsGroup);
            Assert.InRange(g.Ring!.Count, 1, CommandWheel.SlicesPerRing);
            Assert.All(g.Ring, s => Assert.False(s.IsGroup));
        });
        var actions = groups.SelectMany(g => g.Ring!).Select(s => s.Action).ToList();
        Assert.DoesNotContain(InputAction.None, actions);
        Assert.Equal(actions.Count, actions.Distinct().Count());
        // What the pad's buttons don't do themselves is on the wheel: wield (off the right trigger), look, target...
        Assert.Contains(InputAction.Wield, actions);
        Assert.Contains(InputAction.Look, actions);
        Assert.Contains(InputAction.Target, actions);
        Assert.Contains(InputAction.AimWand, actions);
        Assert.Contains(InputAction.CharacterSheet, actions);
    }

    [Fact]
    public void PointingChoosingAndGoingBack()
    {
        var wheel = new CommandWheel(CommandWheel.DefaultLayout());
        Assert.Null(wheel.Choose());                          // closed: nothing
        wheel.Open();
        Assert.True(wheel.IsOpen);
        Assert.Null(wheel.Highlighted);
        Assert.Null(wheel.Choose());                          // nothing pointed at: nothing happens
        Assert.True(wheel.IsOpen);

        wheel.Point(Direction.SouthEast);                     // north first, clockwise: the fourth, Gear
        Assert.Equal("Gear", wheel.HighlightedSlice!.Label);
        Assert.Null(wheel.Choose());                          // a group opens its ring
        Assert.Equal("Gear", wheel.OpenGroup!.Label);
        Assert.Null(wheel.Highlighted);

        wheel.Point(Direction.East);
        Assert.Equal("Drop", wheel.HighlightedSlice!.Label);
        Assert.True(wheel.Back());                            // back to the groups, on the one it came from
        Assert.Null(wheel.OpenGroup);
        Assert.Equal("Gear", wheel.HighlightedSlice!.Label);
        wheel.Choose();
        wheel.Point(Direction.North);
        Assert.Equal(InputAction.Wield, wheel.Choose());     // a command closes the wheel and comes back
        Assert.False(wheel.IsOpen);

        // Open again, it starts on the group used last, and its ring on the command used last.
        wheel.Open();
        Assert.Equal("Gear", wheel.HighlightedSlice!.Label);
        wheel.Choose();
        Assert.Equal("Wield", wheel.HighlightedSlice!.Label);

        Assert.True(wheel.Back());
        Assert.False(wheel.Back());                           // from the groups, back closes it
        Assert.False(wheel.IsOpen);
    }

    [Fact]
    public void AWayWithNoSlice_PointsAtNone()
    {
        var wheel = new CommandWheel([new WheelSlice("Two", Ring: [new WheelSlice("Quaff", InputAction.Quaff), new WheelSlice("Read", InputAction.Read)])]);
        wheel.Open();
        wheel.Point(Direction.North);
        wheel.Choose();
        wheel.Point(Direction.South);                         // only two slices: nothing south
        Assert.Null(wheel.HighlightedSlice);
        wheel.Point(Direction.NorthEast);
        Assert.Equal(InputAction.Read, wheel.Choose());
    }

    [Fact]
    public void ALetGoButton_SaysHowLongItWasHeld_ButNotForMovementOrShifts()
    {
        var mapper = new GamepadMapper(InputBindings.Defaults());
        var released = new List<(InputAction Action, TimeSpan Held)>();
        mapper.ActionReleased += (a, held) => released.Add((a, held));
        var t = TimeSpan.FromSeconds(1);
        mapper.Trigger("RightTrigger", 1, t);
        mapper.Trigger("RightTrigger", 0, t + TimeSpan.FromMilliseconds(400));
        Assert.Equal([(InputAction.CommandWheel, TimeSpan.FromMilliseconds(400))], released);

        released.Clear();
        mapper.ButtonDown("DPadUp", t);
        mapper.ButtonUp("DPadUp", t + TimeSpan.FromMilliseconds(100));      // movement: no
        mapper.ButtonDown("LeftTrigger", t);
        mapper.ButtonUp("LeftTrigger", t + TimeSpan.FromMilliseconds(100)); // a shift (it throws on release instead): no
        Assert.Empty(released);
    }

    [Fact]
    public void TheRightTrigger_OpensTheWheel_AndSavedBindingsMoveWieldOffIt()
    {
        Assert.Equal(InputAction.CommandWheel, InputBindings.Defaults().ForButton("RightTrigger"));
        Assert.Empty(InputBindings.Defaults().ButtonsFor(InputAction.Wield));

        var saved = InputBindings.Defaults();
        saved.Buttons["RightTrigger"] = InputAction.Wield;  // as saved before the wheel
        saved.MoveWieldOffRightTrigger();
        Assert.Equal(InputAction.CommandWheel, saved.ForButton("RightTrigger"));

        // A player who put the wheel elsewhere keeps wield where it is.
        var chosen = InputBindings.Defaults();
        chosen.Buttons["RightTrigger"] = InputAction.Wield;
        chosen.Buttons["Back"] = InputAction.CommandWheel;
        chosen.MoveWieldOffRightTrigger();
        Assert.Equal(InputAction.Wield, chosen.ForButton("RightTrigger"));
    }

    [Fact]
    public void AWheelOfThePlayersOwn_IsSavedAndLoaded()
    {
        var file = Path.Combine(Path.GetTempPath(), $"avaband-wheel-{Guid.NewGuid():N}.json");
        try
        {
            var bindings = InputBindings.Defaults();
            Assert.Equal("Use", bindings.WheelLayout()[0].Label);           // none of their own: the default
            bindings.Wheel = [new WheelSlice("Potions", Ring: [new WheelSlice("Quaff", InputAction.Quaff), new WheelSlice("Throw", InputAction.Throw)])];
            bindings.Save(file);

            var loaded = InputBindings.Load(file);
            var group = Assert.Single(loaded.WheelLayout());
            Assert.Equal("Potions", group.Label);
            Assert.Equal([InputAction.Quaff, InputAction.Throw], group.Ring!.Select(s => s.Action));
        }
        finally
        {
            File.Delete(file);
        }
    }
}
