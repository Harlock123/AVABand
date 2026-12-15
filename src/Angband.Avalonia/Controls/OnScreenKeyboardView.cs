using System.Globalization;
using Angband.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Angband.Avalonia.Controls;

/// <summary>
/// The on-screen keyboard (AVABand's own), as drawn: its keys, the selected one lit, shift and the page
/// shown on their keys, and beneath them the controller's buttons for it, drawn as on the pad in hand.
/// </summary>
public sealed class OnScreenKeyboardView : Border
{
    private readonly KeysControl _keys;
    private readonly WrapPanel _legend = new() { Orientation = Orientation.Horizontal, ItemSpacing = 12, LineSpacing = 4, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = KeysControl.Width };

    public OnScreenKeyboardView(OnScreenKeyboard keyboard)
    {
        Background = new ImmutableSolidColorBrush(Color.FromArgb(0xF2, 0x10, 0x12, 0x1a));
        BorderBrush = new ImmutableSolidColorBrush(Color.FromRgb(0x44, 0x4a, 0x5c));
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(8);
        Padding = new Thickness(10, 10, 10, 8);
        _keys = new KeysControl(keyboard);
        Child = new StackPanel { Spacing = 8, Children = { _keys, _legend } };
    }

    /// <summary>Draws the keys again (after a move, a press, shift or the page).</summary>
    public void Redraw() => _keys.InvalidateVisual();

    /// <summary>The buttons and what they do, as on the pad in hand.</summary>
    public void ShowButtons(IEnumerable<(string Button, string Label)> buttons, PadStyle style)
    {
        _legend.Children.Clear();
        foreach (var (button, label) in buttons)
            _legend.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                Children =
                {
                    new PadButtonGlyph { Button = button, PadStyle = style, VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = label, FontSize = 12, Foreground = new ImmutableSolidColorBrush(Color.FromRgb(0xcc, 0xd4, 0xe2)), VerticalAlignment = VerticalAlignment.Center },
                },
            });
    }

    /// <summary>The keys themselves.</summary>
    private sealed class KeysControl(OnScreenKeyboard keyboard) : Control
    {
        private const double Key = 38, Gap = 4;

        /// <summary>How wide the keys are drawn (the widest row, shift to rub-out, eleven keys).</summary>
        public new const double Width = 11 * (Key + Gap);

        private static readonly IBrush KeyFill = new ImmutableSolidColorBrush(Color.FromRgb(0x24, 0x27, 0x33));
        private static readonly IBrush KeyLit = new ImmutableSolidColorBrush(Color.FromRgb(0x2c, 0x4a, 0x78));
        private static readonly IBrush KeyOn = new ImmutableSolidColorBrush(Color.FromRgb(0x3a, 0x34, 0x22));
        private static readonly IPen Edge = new Pen(new ImmutableSolidColorBrush(Color.FromRgb(0x3c, 0x40, 0x50)), 1);
        private static readonly IPen LitEdge = new Pen(new ImmutableSolidColorBrush(Color.FromRgb(0x8f, 0xc1, 0xff)), 2);
        private static readonly IBrush Ink = new ImmutableSolidColorBrush(Color.FromRgb(0xee, 0xee, 0xf4));
        private static readonly Typeface Face = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);

        protected override Size MeasureOverride(Size availableSize) =>
            new(Width, keyboard.Rows.Count * (Key + Gap));

        public override void Render(DrawingContext context)
        {
            var rows = keyboard.Rows;
            for (var r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                var units = row.Sum(k => k.Width);
                var x = (Bounds.Width - units * (Key + Gap)) / 2;
                for (var c = 0; c < row.Count; c++)
                {
                    var key = row[c];
                    var rect = new Rect(x, r * (Key + Gap), key.Width * (Key + Gap) - Gap, Key);
                    var lit = r == keyboard.Row && c == keyboard.Column;
                    var on = key.Kind == KeyboardKeyKind.Shift && (keyboard.Shift || keyboard.CapsLock)
                             || key.Kind == KeyboardKeyKind.Symbols && keyboard.OnSymbols;
                    context.DrawRectangle(lit ? KeyLit : on ? KeyOn : KeyFill, lit ? LitEdge : Edge, rect, 5, 5);
                    var label = key.Kind == KeyboardKeyKind.Shift && keyboard.CapsLock ? "⇪" : key.Label;
                    var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Face,
                        key.Label.Length > 1 ? 13 : 16, Ink);
                    context.DrawText(text, new Point(rect.Center.X - text.Width / 2, rect.Center.Y - text.Height / 2));
                    x += key.Width * (Key + Gap);
                }
            }
        }
    }
}
