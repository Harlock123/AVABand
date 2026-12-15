using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Geometry;
using Angband.Data;
using Angband.Input;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Angband.Avalonia.Tests;

/// <summary>AVABand's own: Settings → Gamepad (the sticks and the wheel's layout) and chords on the Controls tab.</summary>
public class GamepadTabUiTests
{
    /// <summary>A controller that hands over the capture, for the test to press.</summary>
    private sealed class FakePad : IGamepadService
    {
        public Action<string>? Capture;
        public string Status => "Connected: a test pad";
        public void CaptureNextButton(Action<string> onButton) => Capture = onButton;
        public void UseBindings(InputBindings bindings) { }
    }

    private static (MainWindow Window, MainWindowViewModel Vm, FakePad Pad, List<InputBindings> Saved) Open()
    {
        MainWindow.ShowCreationOnFirstRun = false;
        var vm = new MainWindowViewModel(DataLoader.Load(DataLoader.DefaultDataDirectory), [], new AppSettings(), save: null);
        var pad = new FakePad();
        var saved = new List<InputBindings>();
        vm.UseInput(InputBindings.Defaults(), pad, saved.Add);
        vm.StartGame(42, "warrior");
        TestKit.Give(vm);
        var window = new MainWindow { DataContext = vm, Width = 1280, Height = 760 };
        window.Show();
        return (window, vm, pad, saved);
    }

    private static SettingsWindow GamepadTab(MainWindowViewModel vm)
    {
        var settings = new SettingsWindow { DataContext = vm, Width = 900, Height = 760 };
        settings.Show();
        var tabs = settings.FindControl<TabControl>("Tabs")!;
        tabs.SelectedItem = tabs.Items.OfType<TabItem>().Single(t => (string?)t.Header == "Gamepad");
        Dispatcher.UIThread.RunJobs();
        return settings;
    }

    [AvaloniaFact]
    public void TheWheelEditor_PutsACommandOnARing_AndRenamesItsGroup()
    {
        var (window, vm, _, saved) = Open();
        var settings = GamepadTab(vm);
        var groups = settings.FindControl<ComboBox>("WheelGroupChoice")!;
        groups.SelectedIndex = 2;                                            // Magic
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Magic", vm.WheelEditGroupName);
        Assert.Equal("Cast", vm.WheelSlotRows[0].Choice.Label);
        Assert.Equal(InputAction.None, vm.WheelSlotRows[7].Choice.Action);   // six commands; two ways free

        var slot = settings.GetVisualDescendants().OfType<ComboBox>().Where(c => c.DataContext is WheelSlotRow).Last();
        slot.Focus();
        DialogPad.Handle(settings, InputAction.Confirm);                    // the pad opens the list...
        Assert.True(slot.IsDropDownOpen);
        DialogPad.Handle(settings, InputAction.MoveEast);                   // ...right leaps ten...
        Assert.Equal(DialogPad.PageStep, slot.SelectedIndex);
        DialogPad.Handle(settings, InputAction.MoveSouth);                  // ...down steps one...
        DialogPad.Handle(settings, InputAction.Confirm);                    // ...and A takes it
        Assert.False(slot.IsDropDownOpen);
        Assert.Equal(vm.WheelCommandChoices[DialogPad.PageStep + 1], vm.WheelSlotRows[7].Choice);
                vm.WheelSlotRows[7].Choice = vm.WheelCommandChoices.Single(c => c.Action == InputAction.Inspect);
        var name = settings.FindControl<TextBox>("WheelGroupNameBox")!;
        name.Text = "Spells";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, groups.SelectedIndex);                               // still on the group being renamed
        Assert.Equal("Spells", groups.SelectedItem);
        Assert.NotEmpty(saved);
        Assert.Equal("Spells", vm.Bindings.Wheel![2].Label);
        TileRenderingTests.Save(settings, "settings-gamepad-tab");
        settings.Close();

        window.HandleGamepadAction(InputAction.CommandWheel);               // in play, the wheel is as laid out
        Assert.Contains(vm.WheelView!.Slices, s => s.Label == "Spells");
        window.HandleGamepadAction(InputAction.MoveEast);
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.Equal("Spells", vm.WheelView!.Title);
        Assert.Equal("Inspect", vm.WheelView.Slices[7].Label);
        Assert.Equal("", vm.WheelView.Slices[6].Label);                      // a gap: nothing there, nothing to point at
        Assert.False(vm.WheelView.Slices[6].Available);
        window.HandleGamepadAction(InputAction.MoveWest);
        Assert.DoesNotContain(vm.WheelView.Slices, s => s.Highlighted);
        window.HandleGamepadAction(InputAction.MoveNorthWest);
        window.HandleGamepadAction(InputAction.Confirm);
        Assert.False(vm.IsWheelOpen);
        Assert.True(vm.IsPrompting);                                         // "Examine which item?"

        vm.ResetWheelCommand.Execute(null);
        Assert.Null(vm.Bindings.Wheel);
        Assert.Equal("Magic", vm.WheelGroupNames[2]);
    }

    [AvaloniaFact]
    public void TheSticksSettings_ChangeTheBindings_AndResetPutsThemBack()
    {
        var (_, vm, _, saved) = Open();
        var settings = GamepadTab(vm);
        settings.FindControl<Slider>("DeadZoneSlider")!.Value = 30;
        settings.FindControl<Slider>("RepeatDelaySlider")!.Value = 200;
        settings.FindControl<Slider>("AimIntervalSlider")!.Value = 250;
        settings.FindControl<CheckBox>("SwapSticksCheck")!.IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        var sticks = vm.Bindings.Sticks;
        Assert.Equal(0.3, sticks.DeadZone, 3);
        Assert.Equal(200, sticks.RepeatDelayMs);
        Assert.Equal(250, sticks.AimIntervalMs);
        Assert.True(sticks.SwapSticks);
        Assert.NotEmpty(saved);

        vm.ResetSticksCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(GamepadMapper.StickDeadZone, vm.Bindings.Sticks.DeadZone);
        Assert.False(settings.FindControl<CheckBox>("SwapSticksCheck")!.IsChecked);
        Assert.Equal(50, settings.FindControl<Slider>("DeadZoneSlider")!.Value);
        settings.Close();
    }

    [AvaloniaFact]
    public void SwappedSticks_ShowTheLeftStickAiming_InTheLegend()
    {
        var (window, vm, _, _) = Open();
        vm.NoteInputDevice(InputDevice.Gamepad);
        vm.SwapSticks = true;
        Assert.Contains(vm.PadLegend, i => i.Buttons.Contains(PadGlyphs.LeftStickMove));
        Assert.DoesNotContain(vm.PadLegend, i => i.Buttons.Contains(PadGlyphs.RightStickMove));
        window.Close();
    }

    [AvaloniaFact]
    public void TheControlsTab_BindsAChord_HeldThenPressed()
    {
        var (_, vm, pad, _) = Open();
        var eat = vm.BindingRows.Single(r => r.Action == InputAction.Eat);
        vm.RebindButtonCommand.Execute(eat);
        Assert.Contains("chord", vm.CaptureHint);
        pad.Capture!("LeftShoulder+A");
        Assert.Null(vm.CaptureHint);
        Assert.Equal(InputAction.Eat, vm.Bindings.ForButton("LeftShoulder+A"));
        Assert.Equal("LB + A", vm.BindingRows.Single(r => r.Action == InputAction.Eat).Button);

        var run = vm.BindingRows.Single(r => r.Action == InputAction.Run);   // a shift and the D-pad: running
        vm.RebindButtonCommand.Execute(run);
        pad.Capture!("RightShoulder+DPadUp");
        Assert.Equal(InputAction.Run, vm.Bindings.ForButton("RightShoulder+DPad"));
        Assert.Equal(InputAction.None, vm.Bindings.ForButton("LeftTrigger+DPad"));     // (one button per action)

        vm.RebindButtonCommand.Execute(vm.BindingRows.Single(r => r.Action == InputAction.Quaff));
        pad.Capture!("Y+DPadLeft");                                          // the D-pad can't end any other chord
        Assert.Contains("D-pad", vm.CaptureHint);
        Assert.Equal(InputAction.Quaff, vm.Bindings.ForButton("LeftShoulder"));
    }
}
