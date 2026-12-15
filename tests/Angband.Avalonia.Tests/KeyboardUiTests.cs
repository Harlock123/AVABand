using Angband.Avalonia.Input;
using Angband.Avalonia.ViewModels;
using Angband.Avalonia.Views;
using Angband.Core.Geometry;
using Angband.Data;
using Angband.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Angband.Avalonia.Tests;

/// <summary>AVABand's own: typing with a gamepad on the on-screen keyboard.</summary>
public class KeyboardUiTests
{
    private static (MainWindow Window, MainWindowViewModel Vm) Open()
    {
        PadKeyboard.Close();
        MainWindow.ShowCreationOnFirstRun = false;
        var vm = new MainWindowViewModel(DataLoader.Load(DataLoader.DefaultDataDirectory), [], new AppSettings(), save: null);
        vm.UseInput(InputBindings.Defaults(), null, null);
        vm.StartGame(42, "warrior");
        TestKit.Give(vm);
        var window = new MainWindow { DataContext = vm, Width = 1280, Height = 760 };
        window.Show();
        return (window, vm);
    }

    /// <summary>Moves to the key showing <paramref name="label"/> on this page and presses A.</summary>
    private static void TypeKey(MainWindow window, string label)
    {
        var keys = PadKeyboard.Keyboard;
        for (var r = 0; r < keys.Rows.Count; r++)
        {
            var c = keys.Rows[r].ToList().FindIndex(k => k.Label == label);
            if (c < 0) continue;
            keys.Select(r, c);
            window.HandleGamepadAction(InputAction.Confirm);
            return;
        }
        throw new InvalidOperationException($"No key {label}.");
    }

    /// <summary>Starts inscribing the first item, from the controller.</summary>
    private static Angband.Core.Items.Item InscribeFromThePad(MainWindow window, MainWindowViewModel vm)
    {
        window.HandleGamepadAction(InputAction.Cancel);                 // (the controller in hand)
        vm.HandleAction(InputAction.Inscribe);
        var item = vm.PromptRows[0].Item!;
        vm.PromptKey(vm.PromptRows[0].Letter[0]);
        Assert.True(vm.IsInscribing);
        Dispatcher.UIThread.RunJobs();
        return item;
    }

    [AvaloniaFact]
    public void AnInscriptionFromThePad_OpensTheKeyboard_AndDoneWritesIt()
    {
        var (window, vm) = Open();
        var item = InscribeFromThePad(window, vm);
        Assert.True(PadKeyboard.IsOpen);
        Assert.Equal("InscriptionBox", PadKeyboard.Target?.Name);
        Assert.False(vm.IsPadLegendVisible);                             // the keyboard shows its own buttons

        window.HandleGamepadAction(InputAction.CommandWheel);           // RT: the symbols
        TypeKey(window, "@");
        window.HandleGamepadAction(InputAction.CommandWheel);           // back to the letters
        TypeKey(window, "q");
        TypeKey(window, "1");
        Assert.Equal("@q1", vm.InscriptionText);
        TileRenderingTests.Save(window, "onscreen-keyboard");
        // Centred under the box it types into.
        var layer = global::Avalonia.Controls.Primitives.OverlayLayer.GetOverlayLayer(PadKeyboard.Target!)!;
        var boxAt = PadKeyboard.Target!.TranslatePoint(default, layer)!.Value;
        var boxMiddle = boxAt.X + PadKeyboard.Target!.Bounds.Width / 2;
        Assert.InRange(Canvas.GetLeft(PadKeyboard.View!) + PadKeyboard.View!.DesiredSize.Width / 2, boxMiddle - 2, boxMiddle + 2);
        Assert.True(Canvas.GetTop(PadKeyboard.View!) > boxAt.Y);

        window.HandleGamepadAction(InputAction.OpenSettings);           // Start: done
        Assert.False(PadKeyboard.IsOpen);
        Assert.False(vm.IsInscribing);
        Assert.Equal("@q1", item.Note);
    }

    [AvaloniaFact]
    public void X_RubsOut_Y_Spaces_TheShouldersMoveTheCaret_AndLTShifts()
    {
        var (window, vm) = Open();
        InscribeFromThePad(window, vm);
        var box = PadKeyboard.Target!;
        window.HandleGamepadAction(InputAction.Throw);                  // LT: shift, once
        TypeKey(window, "A");
        TypeKey(window, "b");
        window.HandleGamepadAction(InputAction.Cast);                   // Y: a space
        TypeKey(window, "c");
        Assert.Equal("Ab c", box.Text);
        window.HandleGamepadAction(InputAction.Fire);                   // X: rub out
        Assert.Equal("Ab ", box.Text);
        window.HandleGamepadAction(InputAction.Quaff);                  // LB: the caret back one
        window.HandleGamepadAction(InputAction.Quaff);
        TypeKey(window, "x");
        Assert.Equal("Axb ", box.Text);
        window.HandleGamepadAction(InputAction.Read);                   // RB: on one
        TypeKey(window, "y");
        Assert.Equal("Axby ", box.Text);

        // Typing goes no further than the box allows.
        box.Text = new string('z', box.MaxLength);
        box.CaretIndex = box.MaxLength;
        TypeKey(window, "q");
        Assert.Equal(box.MaxLength, box.Text!.Length);
    }

    [AvaloniaFact]
    public void B_CancelsTheInscription_LeavingTheItemAsItWas()
    {
        var (window, vm) = Open();
        var item = InscribeFromThePad(window, vm);
        var before = item.Note;
        TypeKey(window, "z");
        window.HandleGamepadAction(InputAction.Cancel);
        Assert.False(PadKeyboard.IsOpen);
        Assert.False(vm.IsInscribing);
        Assert.Equal(before, item.Note);

        // The pad's moves and buttons go back to the game.
        var turn = vm.Game.GameTurn;
        window.HandleGamepadAction(InputAction.MoveWest);
        window.HandleGamepadAction(InputAction.MoveEast);
        Assert.NotEqual(turn, vm.Game.GameTurn);
    }

    [AvaloniaFact]
    public void TheStickAndDPad_MoveOverTheKeys()
    {
        var (window, vm) = Open();
        InscribeFromThePad(window, vm);
        Assert.Equal("q", PadKeyboard.Keyboard.Selected.Label);
        window.HandleGamepadAction(InputAction.MoveEast);
        Assert.Equal("w", PadKeyboard.Keyboard.Selected.Label);
        window.HandleRightStick(new StickPush(Direction.South, 0, 1, Initial: true, Held: TimeSpan.Zero));
        Assert.Equal("s", PadKeyboard.Keyboard.Selected.Label);
        window.HandleRightStick(new StickPush(Direction.South, 0, 1, Initial: false, Held: TimeSpan.FromMilliseconds(100)));
        Assert.Equal("s", PadKeyboard.Keyboard.Selected.Label);        // held a moment: not yet another step
    }

    [AvaloniaFact]
    public void InADialog_AOnATextBox_OpensTheKeyboard_AndBClosesItKeepingTheText()
    {
        var (window, _) = Open();
        var creation = window.OpenCharacterCreation();
        window.HandleGamepadAction(InputAction.MoveSouth);
        var name = Assert.IsType<TextBox>(DialogPad.Focused(creation));
        Assert.Equal("NameBox", name.Name);

        window.HandleGamepadAction(InputAction.Confirm);
        Assert.True(PadKeyboard.IsOpen);
        Assert.Same(name, PadKeyboard.Target);
        var before = name.Text ?? "";
        window.HandleGamepadAction(InputAction.Throw);
        TypeKey(window, "B");
        TypeKey(window, "o");
        Assert.Equal(before + "Bo", name.Text);
        TileRenderingTests.Save(creation, "onscreen-keyboard-dialog");

        window.HandleGamepadAction(InputAction.Cancel);                 // B: the keyboard goes; the name stays
        Assert.False(PadKeyboard.IsOpen);
        Assert.Equal(before + "Bo", name.Text);
        Assert.True(creation.IsVisible);
        window.HandleGamepadAction(InputAction.MoveSouth);              // and the D-pad moves through the dialog again
        Assert.NotSame(name, DialogPad.Focused(creation));
        creation.Close();
    }
}
