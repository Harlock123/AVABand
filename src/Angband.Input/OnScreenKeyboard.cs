using Angband.Core.Geometry;

namespace Angband.Input;

/// <summary>What a key of the on-screen keyboard does.</summary>
public enum KeyboardKeyKind { Text, Space, Backspace, Shift, Symbols, Left, Right, Done }

/// <summary>One key: what it shows, what it does, the text it types (for a text key) and how wide it is (in key widths).</summary>
public sealed record KeyboardKey(string Label, KeyboardKeyKind Kind, string Text = "", int Width = 1);

/// <summary>What pressing a key asks of the text box.</summary>
public abstract record KeyboardEdit
{
    public sealed record Type(string Text) : KeyboardEdit;
    public sealed record Backspace : KeyboardEdit;
    public sealed record CaretLeft : KeyboardEdit;
    public sealed record CaretRight : KeyboardEdit;
    public sealed record Done : KeyboardEdit;
    /// <summary>Nothing for the text box (shift or the page changed: redraw the keys).</summary>
    public sealed record None : KeyboardEdit;
}

/// <summary>
/// AVABand's own: a keyboard on the screen, for typing with a gamepad — a name, an inscription, a note.
/// Rows of keys, one selected; a stick or the D-pad moves the selection (up and down keep to the key
/// nearest below or above, rows being of different widths; the edges wrap), and pressing gives back what
/// the text box should do. Shift capitalises the next letter (twice locks it); a second page has the
/// digits' shifted symbols and the punctuation inscriptions use (@, !, {, =, ...). Pure logic, so it is
/// testable without a window.
/// </summary>
public sealed class OnScreenKeyboard
{
    private static readonly IReadOnlyList<IReadOnlyList<KeyboardKey>> Letters =
    [
        Texts("1234567890"),
        Texts("qwertyuiop"),
        Texts("asdfghjkl'"),
        [new("⇧", KeyboardKeyKind.Shift), .. Texts("zxcvbnm,."), new("⌫", KeyboardKeyKind.Backspace)],
        Bottom("&123"),
    ];

    private static readonly IReadOnlyList<IReadOnlyList<KeyboardKey>> SymbolPage =
    [
        Texts("!@#$%^&*()"),
        Texts("-_=+[]{}\\|"),
        Texts(";:\"'<>/?`~"),
        [new("⇧", KeyboardKeyKind.Shift), .. Texts("…,.€£¥°"), new("⌫", KeyboardKeyKind.Backspace)],
        Bottom("abc"),
    ];

    private static KeyboardKey[] Texts(string keys) => [.. keys.Select(c => new KeyboardKey(c.ToString(), KeyboardKeyKind.Text, c.ToString()))];

    private static KeyboardKey[] Bottom(string pageLabel) =>
    [
        new(pageLabel, KeyboardKeyKind.Symbols, Width: 2),
        new("←", KeyboardKeyKind.Left),
        new("space", KeyboardKeyKind.Space, " ", Width: 4),
        new("→", KeyboardKeyKind.Right),
        new("Done", KeyboardKeyKind.Done, Width: 2),
    ];

    /// <summary>The page showing: letters or symbols.</summary>
    public bool OnSymbols { get; private set; }

    /// <summary>The next letter is a capital.</summary>
    public bool Shift { get; private set; }

    /// <summary>Every letter is a capital until shift is pressed again.</summary>
    public bool CapsLock { get; private set; }

    public int Row { get; private set; } = 1;
    public int Column { get; private set; }

    /// <summary>The keys of the page showing, row by row (letters as they would be typed now).</summary>
    public IReadOnlyList<IReadOnlyList<KeyboardKey>> Rows =>
        OnSymbols ? SymbolPage : [.. Letters.Select(row => (IReadOnlyList<KeyboardKey>)[.. row.Select(Cased)])];

    public KeyboardKey Selected => Rows[Row][Column];

    private KeyboardKey Cased(KeyboardKey key) =>
        key.Kind == KeyboardKeyKind.Text && (Shift || CapsLock) && char.IsLetter(key.Text[0])
            ? key with { Label = key.Label.ToUpperInvariant(), Text = key.Text.ToUpperInvariant() }
            : key;

    /// <summary>Back to where it starts: letters, lower case, on "q".</summary>
    public void Reset()
    {
        OnSymbols = Shift = CapsLock = false;
        (Row, Column) = (1, 0);
    }

    /// <summary>Moves the selection a step that way (diagonals: across, then up or down).</summary>
    public void Move(Direction direction)
    {
        var (dx, dy) = (direction.Offset().X, direction.Offset().Y);
        if (dx != 0)
        {
            var row = Rows[Row];
            Column = ((Column + dx) % row.Count + row.Count) % row.Count;
        }
        if (dy != 0)
        {
            var x = Centre(Rows[Row], Column);
            Row = ((Row + dy) % Rows.Count + Rows.Count) % Rows.Count;
            Column = NearestColumn(Rows[Row], x);
        }
    }

    /// <summary>Selects a key directly (a click, or a test).</summary>
    public void Select(int row, int column)
    {
        Row = Math.Clamp(row, 0, Rows.Count - 1);
        Column = Math.Clamp(column, 0, Rows[Row].Count - 1);
    }

    /// <summary>Presses the selected key.</summary>
    public KeyboardEdit Press() => Press(Selected);

    /// <summary>Presses a key; what the text box should do comes back.</summary>
    public KeyboardEdit Press(KeyboardKey key)
    {
        switch (key.Kind)
        {
            case KeyboardKeyKind.Text:
                if (Shift && !CapsLock) Shift = false; // one capital, then back to lower case
                return new KeyboardEdit.Type(key.Text);
            case KeyboardKeyKind.Space: return new KeyboardEdit.Type(" ");
            case KeyboardKeyKind.Backspace: return new KeyboardEdit.Backspace();
            case KeyboardKeyKind.Left: return new KeyboardEdit.CaretLeft();
            case KeyboardKeyKind.Right: return new KeyboardEdit.CaretRight();
            case KeyboardKeyKind.Done: return new KeyboardEdit.Done();
            case KeyboardKeyKind.Shift:
                ToggleShift();
                return new KeyboardEdit.None();
            case KeyboardKeyKind.Symbols:
                ToggleSymbols();
                return new KeyboardEdit.None();
            default:
                return new KeyboardEdit.None();
        }
    }

    /// <summary>Shift: off → once → locked → off.</summary>
    public void ToggleShift()
    {
        if (CapsLock) CapsLock = Shift = false;
        else if (Shift) CapsLock = true;
        else Shift = true;
    }

    /// <summary>The other page, keeping the selection in the same place.</summary>
    public void ToggleSymbols()
    {
        var x = Centre(Rows[Row], Column);
        OnSymbols = !OnSymbols;
        Column = NearestColumn(Rows[Row], x);
    }

    /// <summary>The middle of a key, in key widths from the row's left (rows are centred on a ten-key width).</summary>
    private static double Centre(IReadOnlyList<KeyboardKey> row, int column)
    {
        var left = (10 - row.Sum(k => k.Width)) / 2.0;
        for (var i = 0; i < column; i++) left += row[i].Width;
        return left + row[column].Width / 2.0;
    }

    private static int NearestColumn(IReadOnlyList<KeyboardKey> row, double x)
    {
        var best = 0;
        for (var i = 1; i < row.Count; i++)
            if (Math.Abs(Centre(row, i) - x) < Math.Abs(Centre(row, best) - x)) best = i;
        return best;
    }
}
