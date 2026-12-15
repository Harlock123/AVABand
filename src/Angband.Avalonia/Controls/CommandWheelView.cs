using System.Globalization;
using Angband.Avalonia.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Angband.Avalonia.Controls;

/// <summary>
/// The gamepad's command wheel (AVABand's own), drawn over the map: eight wedges round a hub, the first at
/// the top and the rest clockwise, as the sticks point. The slice pointed at is lit; a group is marked
/// with a chevron; a command with nothing to work on now is dim. The hub names the ring and the hint sits
/// beneath.
/// </summary>
public sealed class CommandWheelView : Control
{
    public static readonly StyledProperty<WheelState?> StateProperty =
        AvaloniaProperty.Register<CommandWheelView, WheelState?>(nameof(State));

    public WheelState? State
    {
        get => GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    static CommandWheelView() => AffectsRender<CommandWheelView>(StateProperty);

    private const double Outer = 190, Inner = 74, Hub = 64, Gap = 0.025; // (radii in pixels; gap in radians)

    private static readonly IBrush Shade = new SolidColorBrush(Color.FromArgb(0x90, 0, 0, 0));
    private static readonly IBrush SliceFill = new SolidColorBrush(Color.FromRgb(0x16, 0x18, 0x22));
    private static readonly IBrush LitFill = new SolidColorBrush(Color.FromRgb(0x2c, 0x4a, 0x78));
    private static readonly IBrush HubFill = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x18));
    private static readonly IPen Edge = new Pen(new SolidColorBrush(Color.FromRgb(0x44, 0x48, 0x58)), 1);
    private static readonly IPen LitEdge = new Pen(new SolidColorBrush(Color.FromRgb(0x8f, 0xc1, 0xff)), 2);
    private static readonly IBrush Text = new SolidColorBrush(Color.FromRgb(0xe6, 0xe6, 0xee));
    private static readonly IBrush DimText = new SolidColorBrush(Color.FromRgb(0x70, 0x70, 0x7c));
    private static readonly IBrush TitleText = new SolidColorBrush(Color.FromRgb(0xf0, 0xdc, 0xa0));
    private static readonly IBrush HintText = new SolidColorBrush(Color.FromRgb(0xb8, 0xc4, 0xd8));
    private static readonly Typeface Face = new(FontFamily.Default);
    private static readonly Typeface BoldFace = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

    protected override Size MeasureOverride(Size availableSize) => new(2 * Outer + 40, 2 * Outer + 60);

    public override void Render(DrawingContext context)
    {
        if (State is not { } state) return;
        context.FillRectangle(Shade, new Rect(Bounds.Size));
        var centre = new Point(Bounds.Width / 2, Bounds.Height / 2 - 14);
        const int slices = Angband.Input.CommandWheel.SlicesPerRing;
        const double step = 2 * Math.PI / slices;
        foreach (var slice in state.Slices)
        {
            // North first, then clockwise: slice i is centred at -90° + 45°·i.
            var mid = -Math.PI / 2 + step * slice.Index;
            context.DrawGeometry(slice.Highlighted ? LitFill : SliceFill, slice.Highlighted ? LitEdge : Edge,
                Wedge(centre, mid - step / 2 + Gap, mid + step / 2 - Gap));
            var labelAt = Polar(centre, (Inner + Outer) / 2, mid);
            var label = slice.IsGroup ? slice.Label + " ›" : slice.Label;
            DrawCentred(context, label, labelAt, slice.Highlighted || slice.IsGroup ? BoldFace : Face, 14,
                slice.Available ? Text : DimText, maxWidth: 104);
        }
        context.DrawEllipse(HubFill, Edge, centre, Hub, Hub);
        DrawCentred(context, state.Title, centre, BoldFace, 16, TitleText, maxWidth: 2 * Hub - 12);
        DrawCentred(context, state.Hint, new Point(centre.X, centre.Y + Outer + 22), Face, 13, HintText, maxWidth: Bounds.Width);
    }

    private static Point Polar(Point centre, double radius, double angle) =>
        new(centre.X + radius * Math.Cos(angle), centre.Y + radius * Math.Sin(angle));

    /// <summary>A ring segment from <paramref name="from"/> to <paramref name="to"/> (radians, clockwise on screen).</summary>
    private static StreamGeometry Wedge(Point centre, double from, double to)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(Polar(centre, Inner, from), true);
        g.LineTo(Polar(centre, Outer, from));
        g.ArcTo(Polar(centre, Outer, to), new Size(Outer, Outer), 0, false, SweepDirection.Clockwise);
        g.LineTo(Polar(centre, Inner, to));
        g.ArcTo(Polar(centre, Inner, from), new Size(Inner, Inner), 0, false, SweepDirection.CounterClockwise);
        g.EndFigure(true);
        return geometry;
    }

    private static void DrawCentred(DrawingContext context, string text, Point at, Typeface face, double size, IBrush brush, double maxWidth)
    {
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, face, size, brush)
        {
            MaxTextWidth = maxWidth,
            TextAlignment = TextAlignment.Center,
        };
        context.DrawText(formatted, new Point(at.X - maxWidth / 2, at.Y - formatted.Height / 2));
    }
}
