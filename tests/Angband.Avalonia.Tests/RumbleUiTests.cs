using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Game;
using Angband.Data;
using Angband.Input;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

namespace Angband.Avalonia.Tests;

/// <summary>AVABand's own: the controller's rumble, in the game.</summary>
public class RumbleUiTests
{
    private sealed class FakePad : IGamepadService
    {
        public readonly List<(double Low, double High, TimeSpan Length)> Buzzes = [];
        public string Status => "Connected: a test pad";
        public void CaptureNextButton(Action<string> onButton) { }
        public void UseBindings(InputBindings bindings) { }
        public void Rumble(double low, double high, TimeSpan length) => Buzzes.Add((low, high, length));
    }

    private static (MainWindowViewModel Vm, FakePad Pad, AppSettings Settings) Open()
    {
        MainWindow.ShowCreationOnFirstRun = false;
        var settings = new AppSettings();
        var vm = new MainWindowViewModel(DataLoader.Load(DataLoader.DefaultDataDirectory), [], settings, save: null);
        var pad = new FakePad();
        vm.UseInput(InputBindings.Defaults(), pad, null);
        vm.StartGame(42, "warrior");
        return (vm, pad, settings);
    }

    private static void Hurt(MainWindowViewModel vm) =>
        vm.Game.Events.Publish(new PlayerHurtEvent(8, vm.Game.Player.Hp - 8, vm.Game.Player.MaxHp));

    [AvaloniaFact]
    public void ABlowTaken_RumblesThePad_OnlyWhileThePadIsBeingPlayed()
    {
        var (vm, pad, _) = Open();
        vm.NoteInputDevice(InputDevice.Keyboard);
        Hurt(vm);
        Assert.Empty(pad.Buzzes);                                // playing on the keyboard: the pad on the desk stays still

        vm.NoteInputDevice(InputDevice.Gamepad);
        Hurt(vm);
        var buzz = Assert.Single(pad.Buzzes);
        Assert.InRange(buzz.Low, 0.01, 0.6);                     // (at the usual 60%)

        vm.StartGame(43, "mage");                                // a new game rumbles too
        vm.NoteInputDevice(InputDevice.Gamepad);
        vm.Game.Events.Publish(new LevelUpEvent(2));
        Assert.Equal(2, pad.Buzzes.Count);
    }

    [AvaloniaFact]
    public void TheGamepadTab_SetsTheStrength_AndTriesIt()
    {
        var (vm, pad, settings) = Open();
        var window = new SettingsWindow { DataContext = vm, Width = 900, Height = 760 };
        window.Show();
        var slider = window.FindControl<Slider>("RumbleSlider")!;
        Assert.Equal(60, slider.Value);
        slider.Value = 100;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(100, settings.PadRumble);
        vm.TryRumbleCommand.Execute(null);
        Assert.Equal(RumbleDirector.Sample.Low, Assert.Single(pad.Buzzes).Low, 3);

        slider.Value = 0;                                        // off
        Dispatcher.UIThread.RunJobs();
        vm.NoteInputDevice(InputDevice.Gamepad);
        vm.Game.Events.Publish(new PlayerDiedEvent("a test", 1));
        Assert.Single(pad.Buzzes);
        window.Close();
    }
}
