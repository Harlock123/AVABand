using Angband.Avalonia.Controls;
using Angband.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace Angband.Avalonia.Input;

/// <summary>
/// AVABand's own: typing with a gamepad. Opens the on-screen keyboard under a text box — in the main window
/// (an inscription, a note, a map pin) or in any dialog (a character's name, last words, a search) — in that
/// window's overlay layer, and while it is open takes the controller: the D-pad or a stick moves over the
/// keys, A types the one lit, X rubs out, Y types a space, LB and RB move the caret, LT is shift, RT turns to
/// the symbols, Start is done and B closes it (the buttons as bound to those commands). Typed text goes
/// into the text box as typing would, its length limit kept.
/// </summary>
public static class PadKeyboard
{
    private static readonly OnScreenKeyboard Keys = new();
    private static TextBox? _box;
    private static OnScreenKeyboardView? _view;
    private static OverlayLayer? _layer;
    private static Action? _onDone, _onCancel;
    private static InputBindings _bindings = InputBindings.Defaults();
    private static PadStyle _style;

    /// <summary>The keyboard is up (and has the controller).</summary>
    public static bool IsOpen => _box is not null;

    /// <summary>The keyboard is up in one of these windows (a main window, or its open dialog).</summary>
    public static bool IsOpenIn(params TopLevel?[] windows) =>
        _box is { } box && TopLevel.GetTopLevel(box) is { } top && windows.Contains(top);

    /// <summary>The text box it types into, while open.</summary>
    public static TextBox? Target => _box;

    /// <summary>The keyboard as drawn, while open (for tests).</summary>
    public static OnScreenKeyboardView? View => _view;

    /// <summary>The keyboard's model (for tests).</summary>
    public static OnScreenKeyboard Keyboard => Keys;

    /// <summary>
    /// Opens the keyboard under <paramref name="box"/>; <paramref name="onDone"/> runs when Done is pressed
    /// (an inscription is written), <paramref name="onCancel"/> when it is closed with B. Returns false if the
    /// text box is not in a window yet.
    /// </summary>
    public static bool Open(TextBox box, InputBindings bindings, PadStyle style, Action? onDone = null, Action? onCancel = null)
    {
        Close();
        if (OverlayLayer.GetOverlayLayer(box) is not { } layer) return false;
        (_box, _layer, _bindings, _style, _onDone, _onCancel) = (box, layer, bindings, style, onDone, onCancel);
        Keys.Reset();
        // Editing from the end of what's there (a keyboard's select-all would let the first key replace it).
        box.Focus();
        box.ClearSelection();
        box.CaretIndex = box.Text?.Length ?? 0;
        _view = new OnScreenKeyboardView(Keys);
        _view.ShowButtons(Legend(), style);
        layer.Children.Add(_view);
        Place();
        // (A box just shown has no size yet: placed again once it's laid out, and whenever it moves.)
        box.PropertyChanged += OnBoxMoved;
        return true;
    }

    /// <summary>Puts the keyboard away (without Done or Cancel happening).</summary>
    public static void Close()
    {
        if (_view is not null) _layer?.Children.Remove(_view);
        if (_box is not null) _box.PropertyChanged -= OnBoxMoved;
        (_box, _view, _layer, _onDone, _onCancel) = (null, null, null, null, null);
    }

    /// <summary>Puts the keyboard away if it is typing into <paramref name="box"/> (the box's own work is over).</summary>
    public static void CloseFor(TextBox box)
    {
        if (ReferenceEquals(_box, box)) Close();
    }

    /// <summary>An action from the controller while the keyboard is up. True if it was used (it always is, while open).</summary>
    public static bool Handle(InputAction action)
    {
        if (_box is not { } box) return false;
        if (!box.IsAttachedToVisualTree() || !box.IsEffectivelyVisible)
        {
            Close(); // (its window or box went away)
            return false;
        }
        if (action.ToDirection() is { } dir) Keys.Move(dir);
        else if (action.ToRunDirection() is { } runDir) Keys.Move(runDir);
        else
        {
            switch (action)
            {
                case InputAction.Confirm: Apply(box, Keys.Press()); break;
                case InputAction.Fire: Apply(box, new KeyboardEdit.Backspace()); break;
                case InputAction.Cast: Apply(box, new KeyboardEdit.Type(" ")); break;
                case InputAction.Quaff: Apply(box, new KeyboardEdit.CaretLeft()); break;
                case InputAction.Read: Apply(box, new KeyboardEdit.CaretRight()); break;
                case InputAction.Throw: Keys.ToggleShift(); break;
                case InputAction.CommandWheel: Keys.ToggleSymbols(); break;
                case InputAction.OpenSettings: Apply(box, new KeyboardEdit.Done()); break;
                case InputAction.Cancel:
                    var cancel = _onCancel;
                    Close();
                    cancel?.Invoke();
                    return true;
            }
        }
        _view?.Redraw();
        return true;
    }

    /// <summary>A push of a stick: a step over the keys (held, more steps after a moment).</summary>
    public static void Stick(StickPush push)
    {
        if (!IsOpen || (!push.Initial && push.Held < TimeSpan.FromMilliseconds(330))) return;
        Keys.Move(push.Direction);
        _view?.Redraw();
    }

    private static void Apply(TextBox box, KeyboardEdit edit)
    {
        var text = box.Text ?? "";
        var (start, end) = (Math.Min(box.SelectionStart, box.SelectionEnd), Math.Max(box.SelectionStart, box.SelectionEnd));
        start = Math.Clamp(start, 0, text.Length);
        end = Math.Clamp(end, 0, text.Length);
        var caret = Math.Clamp(box.CaretIndex, 0, text.Length);
        switch (edit)
        {
            case KeyboardEdit.Type(var typed):
                if (end > start) { text = text.Remove(start, end - start); caret = start; }
                if (box.MaxLength > 0) typed = typed[..Math.Max(0, Math.Min(typed.Length, box.MaxLength - text.Length))];
                if (typed.Length == 0) return;
                Set(box, text.Insert(caret, typed), caret + typed.Length);
                break;
            case KeyboardEdit.Backspace:
                if (end > start) Set(box, text.Remove(start, end - start), start);
                else if (caret > 0) Set(box, text.Remove(caret - 1, 1), caret - 1);
                break;
            case KeyboardEdit.CaretLeft:
                box.ClearSelection();
                box.CaretIndex = Math.Max(0, caret - 1);
                break;
            case KeyboardEdit.CaretRight:
                box.ClearSelection();
                box.CaretIndex = Math.Min(text.Length, caret + 1);
                break;
            case KeyboardEdit.Done:
                var done = _onDone;
                Close();
                done?.Invoke();
                break;
        }
    }

    private static void Set(TextBox box, string text, int caret)
    {
        box.Text = text;
        box.ClearSelection();
        box.CaretIndex = caret;
    }

    private static void OnBoxMoved(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Visual.BoundsProperty) Place();
    }

    /// <summary>Under the text box, or above it if there is no room below; kept within the window.</summary>
    private static void Place()
    {
        if (_box is not { } box || _view is not { } view || _layer is not { } layer) return;
        view.Measure(Size.Infinity);
        var size = view.DesiredSize;
        var below = box.TranslatePoint(new Point(0, box.Bounds.Height + 6), layer) ?? default;
        var above = box.TranslatePoint(new Point(0, -size.Height - 6), layer) ?? default;
        // (The overlay layer covers its window, but has no size of its own until it's first laid out.)
        var area = layer.Bounds.Width > 0 ? layer.Bounds.Size : TopLevel.GetTopLevel(box)?.Bounds.Size ?? default;
        var at = below.Y + size.Height <= area.Height || above.Y < 0 ? below : above;
        var x = Math.Clamp(at.X + box.Bounds.Width / 2 - size.Width / 2, 4, Math.Max(4, area.Width - size.Width - 4));
        Canvas.SetLeft(view, x);
        Canvas.SetTop(view, Math.Max(4, at.Y));
    }

    /// <summary>The buttons for the keyboard, as bound.</summary>
    private static IEnumerable<(string Button, string Label)> Legend()
    {
        IEnumerable<(string, string)> Bound(InputAction action, string label) =>
            _bindings.ButtonsFor(action).Where(b => !b.Contains('+')).Take(1).Select(b => (b, label));
        return
        [
            (PadGlyphs.DPad, "Move"),
            .. Bound(InputAction.Confirm, "Type"),
            .. Bound(InputAction.Fire, "Rub out"),
            .. Bound(InputAction.Cast, "Space"),
            .. Bound(InputAction.Throw, "Shift"),
            .. Bound(InputAction.CommandWheel, "Symbols"),
            .. Bound(InputAction.Quaff, "Caret ←"),
            .. Bound(InputAction.Read, "Caret →"),
            .. Bound(InputAction.OpenSettings, "Done"),
            .. Bound(InputAction.Cancel, "Close"),
        ];
    }
}
