namespace Angband.Input;

/// <summary>Which family of controller the buttons are named and drawn for.</summary>
public enum PadStyle { Xbox, PlayStation, Nintendo }

/// <summary>What kind of control a button is, for drawing its icon.</summary>
public enum PadGlyphShape { FaceButton, Shoulder, Trigger, Stick, StickPress, DPad, Menu }

/// <summary>
/// AVABand's own: what the gamepad's buttons are called on each family of controller. The bindings name
/// buttons by position, as SDL reports them with button labels off (A is always the bottom face button);
/// here they get the names printed on the pad in hand — A, ✕ or B; LB, L1 or L; and so on. Besides the
/// real buttons there are names for whole controls, for hints: <see cref="LeftStickMove"/>,
/// <see cref="RightStickMove"/> and <see cref="DPad"/>.
/// </summary>
public static class PadGlyphs
{
    /// <summary>The left stick pushed (any way).</summary>
    public const string LeftStickMove = "LeftStickMove";
    /// <summary>The right stick pushed (any way).</summary>
    public const string RightStickMove = "RightStickMove";
    /// <summary>The D-pad (any way).</summary>
    public const string DPad = "DPad";

    /// <summary>The family a controller type (SDL's name for it, such as "PS5" or "NintendoSwitchPro") belongs to.</summary>
    public static PadStyle StyleForType(string? sdlType) => sdlType switch
    {
        null => PadStyle.Xbox,
        _ when sdlType.Contains("PS", StringComparison.OrdinalIgnoreCase) => PadStyle.PlayStation,
        _ when sdlType.Contains("Nintendo", StringComparison.OrdinalIgnoreCase) || sdlType.Contains("Joycon", StringComparison.OrdinalIgnoreCase) => PadStyle.Nintendo,
        _ => PadStyle.Xbox, // Xbox pads, and the many that copy them (Stadia, Luna, Shield, unknown)
    };

    /// <summary>The kind of control a button is.</summary>
    public static PadGlyphShape Shape(string button) => button switch
    {
        "A" or "B" or "X" or "Y" => PadGlyphShape.FaceButton,
        "LeftShoulder" or "RightShoulder" => PadGlyphShape.Shoulder,
        "LeftTrigger" or "RightTrigger" => PadGlyphShape.Trigger,
        LeftStickMove or RightStickMove => PadGlyphShape.Stick,
        "LeftStick" or "RightStick" => PadGlyphShape.StickPress,
        DPad or "DPadUp" or "DPadDown" or "DPadLeft" or "DPadRight" => PadGlyphShape.DPad,
        _ => PadGlyphShape.Menu,
    };

    /// <summary>
    /// The short label on the button's icon: "A", "✕", "LB", "L1", "ZL", "R3"... A Nintendo pad's
    /// face buttons are lettered the other way round from an Xbox pad's: the bottom one is B.
    /// </summary>
    public static string Label(string button, PadStyle style) => (style, button) switch
    {
        (PadStyle.PlayStation, "A") => "✕",
        (PadStyle.PlayStation, "B") => "○",
        (PadStyle.PlayStation, "X") => "□",
        (PadStyle.PlayStation, "Y") => "△",
        (PadStyle.Nintendo, "A") => "B",
        (PadStyle.Nintendo, "B") => "A",
        (PadStyle.Nintendo, "X") => "Y",
        (PadStyle.Nintendo, "Y") => "X",
        (_, "A" or "B" or "X" or "Y") => button,
        (PadStyle.Xbox, "LeftShoulder") => "LB",
        (PadStyle.Xbox, "RightShoulder") => "RB",
        (PadStyle.Xbox, "LeftTrigger") => "LT",
        (PadStyle.Xbox, "RightTrigger") => "RT",
        (PadStyle.PlayStation, "LeftShoulder") => "L1",
        (PadStyle.PlayStation, "RightShoulder") => "R1",
        (PadStyle.PlayStation, "LeftTrigger") => "L2",
        (PadStyle.PlayStation, "RightTrigger") => "R2",
        (PadStyle.Nintendo, "LeftShoulder") => "L",
        (PadStyle.Nintendo, "RightShoulder") => "R",
        (PadStyle.Nintendo, "LeftTrigger") => "ZL",
        (PadStyle.Nintendo, "RightTrigger") => "ZR",
        (PadStyle.PlayStation, "LeftStick") => "L3",
        (PadStyle.PlayStation, "RightStick") => "R3",
        (_, "LeftStick") => "LS",
        (_, "RightStick") => "RS",
        (_, LeftStickMove) => "L",
        (_, RightStickMove) => "R",
        (PadStyle.Xbox, "Back") => "View",
        (PadStyle.Xbox, "Start") => "Menu",
        (PadStyle.PlayStation, "Back") => "Create",
        (PadStyle.PlayStation, "Start") => "Options",
        (PadStyle.Nintendo, "Back") => "−",
        (PadStyle.Nintendo, "Start") => "+",
        (_, "Guide") => "Home",
        (_, "DPadUp") => "↑",
        (_, "DPadDown") => "↓",
        (_, "DPadLeft") => "←",
        (_, "DPadRight") => "→",
        (_, DPad) => "✚",
        _ => button,
    };

    /// <summary>
    /// The button's name in words, for text (a status line, a list): "A", "Cross", "LB", "L1", "ZL",
    /// "right stick", "D-pad up"... A chord ("LeftTrigger+A") is named part by part ("LT + A").
    /// </summary>
    public static string Name(string button, PadStyle style)
    {
        if (button.Contains('+') && button.Length > 1)
            return string.Join(" + ", button.Split('+').Select(part => part == DPad ? "D-pad" : Name(part, style)));
        return (style, button) switch
        {
            (PadStyle.PlayStation, "A") => "Cross",
            (PadStyle.PlayStation, "B") => "Circle",
            (PadStyle.PlayStation, "X") => "Square",
            (PadStyle.PlayStation, "Y") => "Triangle",
            (PadStyle.Nintendo, "Back") => "Minus",
            (PadStyle.Nintendo, "Start") => "Plus",
            (_, LeftStickMove) => "left stick",
            (_, RightStickMove) => "right stick",
            (_, DPad) => "D-pad",
            (_, "DPadUp") => "D-pad up",
            (_, "DPadDown") => "D-pad down",
            (_, "DPadLeft") => "D-pad left",
            (_, "DPadRight") => "D-pad right",
            _ => Label(button, style),
        };
    }
}
