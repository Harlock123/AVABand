using Angband.Input;

namespace Angband.Tests;

/// <summary>AVABand's own: the gamepad's buttons named as on the controller in hand.</summary>
public class PadGlyphsTests
{
    [Theory]
    [InlineData("ControllerTypeXbox360", PadStyle.Xbox)]
    [InlineData("ControllerTypeXboxone", PadStyle.Xbox)]
    [InlineData("ControllerTypePS3", PadStyle.PlayStation)]
    [InlineData("ControllerTypePS4", PadStyle.PlayStation)]
    [InlineData("ControllerTypePS5", PadStyle.PlayStation)]
    [InlineData("ControllerTypeNintendoSwitchPro", PadStyle.Nintendo)]
    [InlineData("ControllerTypeNintendoSwitchJoyconPair", PadStyle.Nintendo)]
    [InlineData("ControllerTypeGoogleStadia", PadStyle.Xbox)]
    [InlineData("ControllerTypeUnknown", PadStyle.Xbox)]
    [InlineData(null, PadStyle.Xbox)]
    public void SdlsControllerTypes_FallIntoFamilies(string? type, PadStyle style) => Assert.Equal(style, PadGlyphs.StyleForType(type));

    [Fact]
    public void TheFaceButtons_AreNamedAsPrintedOnEachPad()
    {
        // The bindings go by position (A is the bottom button); a Nintendo pad prints B there.
        Assert.Equal(["A", "B", "X", "Y"], new[] { "A", "B", "X", "Y" }.Select(b => PadGlyphs.Label(b, PadStyle.Xbox)));
        Assert.Equal(["✕", "○", "□", "△"], new[] { "A", "B", "X", "Y" }.Select(b => PadGlyphs.Label(b, PadStyle.PlayStation)));
        Assert.Equal(["B", "A", "Y", "X"], new[] { "A", "B", "X", "Y" }.Select(b => PadGlyphs.Label(b, PadStyle.Nintendo)));
        Assert.Equal(["Cross", "Circle", "Square", "Triangle"], new[] { "A", "B", "X", "Y" }.Select(b => PadGlyphs.Name(b, PadStyle.PlayStation)));
    }

    [Fact]
    public void ShouldersTriggersSticksAndMenus_ByFamily()
    {
        string[] buttons = ["LeftShoulder", "RightTrigger", "RightStick", "Back", "Start"];
        Assert.Equal(["LB", "RT", "RS", "View", "Menu"], buttons.Select(b => PadGlyphs.Name(b, PadStyle.Xbox)));
        Assert.Equal(["L1", "R2", "R3", "Create", "Options"], buttons.Select(b => PadGlyphs.Name(b, PadStyle.PlayStation)));
        Assert.Equal(["L", "ZR", "RS", "Minus", "Plus"], buttons.Select(b => PadGlyphs.Name(b, PadStyle.Nintendo)));
        Assert.Equal("right stick", PadGlyphs.Name(PadGlyphs.RightStickMove, PadStyle.Xbox));
        Assert.Equal("D-pad up", PadGlyphs.Name("DPadUp", PadStyle.Nintendo));
    }

    [Fact]
    public void AChord_IsNamedPartByPart()
    {
        Assert.Equal("LT + A", PadGlyphs.Name("LeftTrigger+A", PadStyle.Xbox));
        Assert.Equal("L2 + Cross", PadGlyphs.Name("LeftTrigger+A", PadStyle.PlayStation));
        Assert.Equal("ZL + D-pad", PadGlyphs.Name("LeftTrigger+DPad", PadStyle.Nintendo));
    }

    [Fact]
    public void Shapes_ForDrawing()
    {
        Assert.Equal(PadGlyphShape.FaceButton, PadGlyphs.Shape("Y"));
        Assert.Equal(PadGlyphShape.Shoulder, PadGlyphs.Shape("RightShoulder"));
        Assert.Equal(PadGlyphShape.Trigger, PadGlyphs.Shape("LeftTrigger"));
        Assert.Equal(PadGlyphShape.Stick, PadGlyphs.Shape(PadGlyphs.RightStickMove));
        Assert.Equal(PadGlyphShape.StickPress, PadGlyphs.Shape("LeftStick"));
        Assert.Equal(PadGlyphShape.DPad, PadGlyphs.Shape(PadGlyphs.DPad));
        Assert.Equal(PadGlyphShape.Menu, PadGlyphs.Shape("Start"));
    }
}
