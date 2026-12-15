using Angband.Core.Geometry;
using Angband.Input;

namespace Angband.Tests;

/// <summary>AVABand's own: the on-screen keyboard for typing with a gamepad (its logic).</summary>
public class OnScreenKeyboardTests
{
    private static string Type(OnScreenKeyboard keys, string key)
    {
        for (var r = 0; r < keys.Rows.Count; r++)
            for (var c = 0; c < keys.Rows[r].Count; c++)
                if (keys.Rows[r][c].Label == key)
                {
                    keys.Select(r, c);
                    return keys.Press() is KeyboardEdit.Type(var text) ? text : "";
                }
        throw new InvalidOperationException($"No key {key} on this page.");
    }

    [Fact]
    public void ItStartsOnQ_AndMovesWrappingAtTheEdges()
    {
        var keys = new OnScreenKeyboard();
        Assert.Equal("q", keys.Selected.Label);
        keys.Move(Direction.West);
        Assert.Equal("p", keys.Selected.Label);                         // round to the row's other end
        keys.Move(Direction.South);
        Assert.Equal("'", keys.Selected.Label);                         // the key below
        keys.Move(Direction.North);
        keys.Move(Direction.North);
        Assert.Equal("0", keys.Selected.Label);
        keys.Move(Direction.North);
        Assert.Equal(KeyboardKeyKind.Done, keys.Selected.Kind);        // up from the top: the bottom row, nearest below
    }

    [Fact]
    public void UpAndDown_KeepToTheNearestKey_AcrossRowsOfDifferentWidths()
    {
        var keys = new OnScreenKeyboard();
        keys.Select(2, 4);                                               // g
        keys.Move(Direction.South);
        Assert.Equal("v", keys.Selected.Label);                          // (the shift key moves the row along)
        keys.Move(Direction.South);
        Assert.Equal(KeyboardKeyKind.Space, keys.Selected.Kind);         // the wide space bar is under the middle
        keys.Move(Direction.North);
        Assert.Contains(keys.Selected.Label, new[] { "c", "v", "b", "n" });
    }

    [Fact]
    public void Shift_CapitalisesOnce_OrLocksWhenPressedTwice()
    {
        var keys = new OnScreenKeyboard();
        keys.ToggleShift();
        Assert.Equal("H", Type(keys, "H"));
        Assert.Equal("i", Type(keys, "i"));                              // back to lower case
        keys.ToggleShift();
        keys.ToggleShift();
        Assert.True(keys.CapsLock);
        Assert.Equal("O", Type(keys, "O"));
        Assert.Equal("K", Type(keys, "K"));
        keys.ToggleShift();
        Assert.False(keys.CapsLock || keys.Shift);
        Assert.Equal("1", Type(keys, "1"));                              // digits don't change
    }

    [Fact]
    public void TheSymbolsPage_HasWhatInscriptionsUse()
    {
        var keys = new OnScreenKeyboard();
        keys.ToggleSymbols();
        Assert.True(keys.OnSymbols);
        Assert.Equal("@!{}=", string.Concat(new[] { "@", "!", "{", "}", "=" }.Select(k => Type(keys, k))));
        keys.Select(4, 0);
        Assert.IsType<KeyboardEdit.None>(keys.Press());                 // the page key: back to the letters
        Assert.False(keys.OnSymbols);
    }

    [Fact]
    public void TheOtherKeys_SayWhatToDo()
    {
        var keys = new OnScreenKeyboard();
        KeyboardEdit Press(KeyboardKeyKind kind)
        {
            var row = keys.Rows.Select((r, i) => (r, i)).First(x => x.r.Any(k => k.Kind == kind));
            keys.Select(row.i, row.r.ToList().FindIndex(k => k.Kind == kind));
            return keys.Press();
        }
        Assert.Equal(new KeyboardEdit.Type(" "), Press(KeyboardKeyKind.Space));
        Assert.IsType<KeyboardEdit.Backspace>(Press(KeyboardKeyKind.Backspace));
        Assert.IsType<KeyboardEdit.CaretLeft>(Press(KeyboardKeyKind.Left));
        Assert.IsType<KeyboardEdit.CaretRight>(Press(KeyboardKeyKind.Right));
        Assert.IsType<KeyboardEdit.Done>(Press(KeyboardKeyKind.Done));
        keys.Reset();
        Assert.Equal("q", keys.Selected.Label);
    }
}
