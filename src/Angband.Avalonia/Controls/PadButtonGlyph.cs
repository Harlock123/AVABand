using System.Globalization;
using Angband.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Angband.Avalonia.Controls;

/// <summary>
/// A gamepad button drawn as it looks on the controller in hand (AVABand's own): an Xbox pad's coloured
/// A, B, X and Y; a PlayStation pad's cross, circle, square and triangle (drawn, not typed, so no font is
/// needed); a Nintendo pad's letters; shoulders and triggers as tabs, sticks as rings, the D-pad as a
/// cross and the small buttons as pills, each with its name for that family.
/// </summary>
public sealed class PadButtonGlyph : Control
{
    public static readonly StyledProperty<string?> ButtonProperty =
        AvaloniaProperty.Register<PadButtonGlyph, string?>(nameof(Button));

    public static readonly StyledProperty<PadStyle> PadStyleProperty =
        AvaloniaProperty.Register<PadButtonGlyph, PadStyle>(nameof(PadStyle));

    /// <summary>The button, by the bindings' name ("A", "LeftShoulder", "DPad", "RightStickMove"...).</summary>
    public string? Button
    {
        get => GetValue(ButtonProperty);
        set => SetValue(ButtonProperty, value);
    }

    public PadStyle PadStyle
    {
        get => GetValue(PadStyleProperty);
        set => SetValue(PadStyleProperty, value);
    }

    static PadButtonGlyph()
    {
        AffectsRender<PadButtonGlyph>(ButtonProperty, PadStyleProperty);
        AffectsMeasure<PadButtonGlyph>(ButtonProperty, PadStyleProperty);
    }

    private const double Size = 22;

    private static readonly IBrush Plain = Brush(0x2a, 0x2d, 0x38);
    private static readonly IPen Rim = new Pen(Brush(0x6a, 0x70, 0x84), 1.2);
    private static readonly IBrush Ink = Brush(0xee, 0xee, 0xf4);
    private static readonly IBrush DarkInk = Brush(0x14, 0x14, 0x18);
    private static readonly Typeface Face = new(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);

    private static IBrush Brush(byte r, byte g, byte b) => new ImmutableSolidColorBrush(Color.FromRgb(r, g, b));

    /// <summary>An Xbox face button's colour.</summary>
    private static IBrush XboxColour(string button) => button switch
    {
        "A" => Brush(0x5b, 0xb3, 0x3c),
        "B" => Brush(0xe0, 0x45, 0x3c),
        "X" => Brush(0x3b, 0x7b, 0xd9),
        _ => Brush(0xe8, 0xb8, 0x26),
    };

    /// <summary>A PlayStation symbol's colour.</summary>
    private static IBrush PlayStationColour(string button) => button switch
    {
        "A" => Brush(0x7c, 0xb2, 0xe8),
        "B" => Brush(0xe8, 0x67, 0x6a),
        "X" => Brush(0xd8, 0x8b, 0xcb),
        _ => Brush(0x3f, 0xc6, 0xa6),
    };

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Button is not { } button) return default;
        return PadGlyphs.Shape(button) switch
        {
            PadGlyphShape.Shoulder or PadGlyphShape.Trigger => new Size(Math.Max(30, TextWidth(PadGlyphs.Label(button, PadStyle), 11) + 12), Size),
            PadGlyphShape.Menu => new Size(Math.Max(26, TextWidth(PadGlyphs.Label(button, PadStyle), 10.5) + 14), Size),
            _ => new Size(Size, Size),
        };
    }

    public override void Render(DrawingContext context)
    {
        if (Button is not { } button) return;
        var bounds = new Rect(Bounds.Size);
        var centre = bounds.Center;
        var label = PadGlyphs.Label(button, PadStyle);
        switch (PadGlyphs.Shape(button))
        {
            case PadGlyphShape.FaceButton when PadStyle == PadStyle.Xbox:
                context.DrawEllipse(XboxColour(button), null, centre, Size / 2, Size / 2);
                Text(context, label, centre, 12.5, button == "Y" ? DarkInk : Ink);
                break;
            case PadGlyphShape.FaceButton when PadStyle == PadStyle.PlayStation:
                context.DrawEllipse(Plain, Rim, centre, Size / 2 - 0.6, Size / 2 - 0.6);
                PlayStationSymbol(context, button, centre);
                break;
            case PadGlyphShape.FaceButton:
                context.DrawEllipse(Plain, Rim, centre, Size / 2 - 0.6, Size / 2 - 0.6);
                Text(context, label, centre, 12.5, Ink);
                break;
            case PadGlyphShape.Shoulder:
                context.DrawRectangle(Plain, Rim, bounds.Deflate(new Thickness(0.6, 3, 0.6, 3)), 4, 4);
                Text(context, label, centre, 11, Ink);
                break;
            case PadGlyphShape.Trigger:
                // A tab, rounded at the top as a trigger is.
                context.DrawRectangle(Plain, Rim, bounds.Deflate(0.6), 8, 3);
                Text(context, label, centre, 11, Ink);
                break;
            case PadGlyphShape.Stick:
                context.DrawEllipse(Plain, Rim, centre, Size / 2 - 0.6, Size / 2 - 0.6);
                context.DrawEllipse(null, Rim, centre, Size / 2 - 4.5, Size / 2 - 4.5);
                Text(context, label, centre, 10, Ink);
                break;
            case PadGlyphShape.StickPress:
                context.DrawEllipse(Plain, Rim, centre, Size / 2 - 0.6, Size / 2 - 0.6);
                Text(context, label, centre, 9.5, Ink);
                break;
            case PadGlyphShape.DPad:
                DPadCross(context, centre, button);
                break;
            default:
                context.DrawRectangle(Plain, Rim, bounds.Deflate(new Thickness(0.6, 3.5, 0.6, 3.5)), 7, 7);
                Text(context, label, centre, 10.5, Ink);
                break;
        }
    }

    /// <summary>Cross, circle, square or triangle, in their colours.</summary>
    private static void PlayStationSymbol(DrawingContext context, string button, Point c)
    {
        var colour = PlayStationColour(button);
        var pen = new Pen(colour, 1.8);
        const double r = 5.2;
        switch (button)
        {
            case "A":
                context.DrawLine(pen, new Point(c.X - r, c.Y - r), new Point(c.X + r, c.Y + r));
                context.DrawLine(pen, new Point(c.X - r, c.Y + r), new Point(c.X + r, c.Y - r));
                break;
            case "B":
                context.DrawEllipse(null, pen, c, r, r);
                break;
            case "X":
                context.DrawRectangle(null, pen, new Rect(c.X - r + 0.6, c.Y - r + 0.6, 2 * r - 1.2, 2 * r - 1.2));
                break;
            default:
                var triangle = new StreamGeometry();
                using (var g = triangle.Open())
                {
                    g.BeginFigure(new Point(c.X, c.Y - r - 0.4), false);
                    g.LineTo(new Point(c.X + r + 0.6, c.Y + r * 0.8));
                    g.LineTo(new Point(c.X - r - 0.6, c.Y + r * 0.8));
                    g.EndFigure(true);
                }
                context.DrawGeometry(null, pen, triangle);
                break;
        }
    }

    /// <summary>The D-pad: a plus, with the arm pressed (if one is named) lit.</summary>
    private static void DPadCross(DrawingContext context, Point c, string button)
    {
        const double arm = 10, half = 3.6;
        var cross = new StreamGeometry();
        using (var g = cross.Open())
        {
            g.BeginFigure(new Point(c.X - half, c.Y - arm), true);
            foreach (var (x, y) in new[]
                     {
                         (half, -arm), (half, -half), (arm, -half), (arm, half), (half, half), (half, arm),
                         (-half, arm), (-half, half), (-arm, half), (-arm, -half), (-half, -half),
                     })
                g.LineTo(new Point(c.X + x, c.Y + y));
            g.EndFigure(true);
        }
        context.DrawGeometry(Plain, Rim, cross);
        var lit = button switch
        {
            "DPadUp" => new Rect(c.X - half + 1, c.Y - arm + 1, 2 * half - 2, arm - half - 1),
            "DPadDown" => new Rect(c.X - half + 1, c.Y + half, 2 * half - 2, arm - half - 1),
            "DPadLeft" => new Rect(c.X - arm + 1, c.Y - half + 1, arm - half - 1, 2 * half - 2),
            "DPadRight" => new Rect(c.X + half, c.Y - half + 1, arm - half - 1, 2 * half - 2),
            _ => (Rect?)null,
        };
        if (lit is { } r) context.FillRectangle(Ink, r);
    }

    private static double TextWidth(string text, double size) =>
        new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, Ink).Width;

    private static void Text(DrawingContext context, string text, Point centre, double size, IBrush brush)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush);
        context.DrawText(formatted, new Point(centre.X - formatted.Width / 2, centre.Y - formatted.Height / 2));
    }
}
