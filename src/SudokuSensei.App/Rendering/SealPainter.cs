using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// A seal stamp across the middle of the board: a double border round spaced capitals, tilted a
/// little, with the uneven texture of a real stamp (specks where the ink did not take, one side
/// pressed lighter than the other).
/// </summary>
public static class SealPainter
{
    public static readonly Color Ink = InkBrush.Sumi;
    public static readonly Color Red = DigitPainter.Shu;

    public static Drawing Paint(BoardLayout layout, string text, Color color, int seed)
    {
        // A stable hash of the text (string.GetHashCode changes from run to run).
        int textHash = text.Aggregate(17, (h, ch) => unchecked(h * 31 + ch));
        var rng = new Random(unchecked(seed * 2_609 + textHash));
        double cell = layout.Cell;

        Geometry letters = SpacedText(text.ToUpperInvariant(), cell * 0.78);
        Rect t = letters.Bounds;
        double padX = cell * 0.62, padY = cell * 0.4;
        var outer = new Rect(t.X - padX, t.Y - padY, t.Width + 2 * padX, t.Height + 2 * padY);

        // Thick outer border, thin inner border, letters.
        var shape = new GeometryGroup { FillRule = FillRule.Nonzero };
        shape.Children.Add(Ring(outer, cell * 0.1, cell * 0.12));
        shape.Children.Add(Ring(Deflated(outer, cell * 0.18), cell * 0.035, cell * 0.06));
        shape.Children.Add(letters);

        // Centre it on the board and tilt it, as a stamp is never pressed quite straight.
        var place = new TransformGroup();
        place.Children.Add(new TranslateTransform(-(outer.X + outer.Width / 2), -(outer.Y + outer.Height / 2)));
        place.Children.Add(new RotateTransform(-7 + rng.NextDouble() * 2));
        Rect g = layout.Grid;
        place.Children.Add(new TranslateTransform(g.X + g.Width / 2, g.Y + g.Height / 2));
        shape.Transform = place;
        shape.Freeze();

        Rect bounds = shape.Bounds;
        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
        {
            // A pale backing so the seal reads cleanly over the digits beneath it.
            var backing = new RectangleGeometry(Deflated(outer, cell * 0.04), cell * 0.12, cell * 0.12) { Transform = place };
            var paperTone = new SolidColorBrush(Color.FromArgb(205, 0xF4, 0xEE, 0xE0));
            paperTone.Freeze();
            dc.DrawGeometry(paperTone, null, backing);

            var fill = new SolidColorBrush(Color.FromArgb(225, color.R, color.G, color.B));
            fill.Freeze();
            dc.DrawGeometry(fill, null, shape);

            dc.PushClip(shape);

            // One side pressed lighter than the other.
            var pressure = new LinearGradientBrush(
                Color.FromArgb(0, 0xF4, 0xEE, 0xE0), Color.FromArgb(70, 0xF4, 0xEE, 0xE0),
                rng.NextDouble() * 360);
            pressure.Freeze();
            dc.DrawRectangle(pressure, null, bounds);

            // Specks of paper where the ink did not take.
            var speckGeometry = new StreamGeometry();
            using (StreamGeometryContext ctx = speckGeometry.Open())
            {
                int count = (int)(bounds.Width * bounds.Height / 45);
                for (int i = 0; i < count; i++)
                {
                    var c = new Point(bounds.X + rng.NextDouble() * bounds.Width, bounds.Y + rng.NextDouble() * bounds.Height);
                    double r = 0.4 + rng.NextDouble() * rng.NextDouble() * 2.2;
                    ctx.BeginFigure(new Point(c.X - r, c.Y), true, true);
                    ctx.ArcTo(new Point(c.X + r, c.Y), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
                    ctx.ArcTo(new Point(c.X - r, c.Y), new Size(r, r), 0, false, SweepDirection.Clockwise, false, false);
                }
            }
            speckGeometry.Freeze();
            var paper = new SolidColorBrush(Color.FromArgb(170, 0xF4, 0xEE, 0xE0));
            paper.Freeze();
            dc.DrawGeometry(paper, null, speckGeometry);

            dc.Pop();
        }
        group.Freeze();
        return group;
    }

    /// <summary>Capitals laid out one by one with extra space between them, as engraved seals are.</summary>
    private static Geometry SpacedText(string text, double size)
    {
        var typeface = new Typeface(new FontFamily("Palatino Linotype"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var group = new GeometryGroup { FillRule = FillRule.Nonzero };
        double x = 0, tracking = size * 0.2;
        foreach (char ch in text)
        {
            var formatted = new FormattedText(ch.ToString(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                typeface, size, Brushes.Black, pixelsPerDip: 1.0);
            group.Children.Add(formatted.BuildGeometry(new Point(x, 0)));
            x += formatted.WidthIncludingTrailingWhitespace + tracking;
        }
        group.Freeze();
        return group;
    }

    /// <summary>A rounded rectangular band of the given thickness, just inside <paramref name="r"/>.</summary>
    private static Geometry Ring(Rect r, double thickness, double radius)
    {
        var outer = new RectangleGeometry(r, radius, radius);
        var inner = new RectangleGeometry(Deflated(r, thickness), Math.Max(0, radius - thickness), Math.Max(0, radius - thickness));
        return new CombinedGeometry(GeometryCombineMode.Exclude, outer, inner);
    }

    private static Rect Deflated(Rect r, double by)
    {
        r.Inflate(-by, -by);
        return r;
    }
}
