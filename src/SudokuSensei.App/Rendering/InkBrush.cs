using System.Windows;
using System.Windows.Media;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// Builds sumi-e style brush strokes as filled outlines: a centre line that drifts slightly
/// like a hand, a width that swells where the brush lands and tapers where it lifts, and
/// slightly ragged edges where the ink meets the paper fibres.
/// </summary>
public static class InkBrush
{
    public static readonly Color Sumi = Color.FromRgb(0x1C, 0x1A, 0x17);

    /// <summary>Draws one stroke from <paramref name="start"/> to <paramref name="end"/>.</summary>
    public static void Draw(DrawingContext dc, Point start, Point end, double width, Color ink, double opacity, Random rng)
    {
        Geometry outline = StrokeOutline(start, end, width, rng);

        // A faint halo first: ink wicking into the paper around the stroke.
        var bleed = new Pen(new SolidColorBrush(Color.FromArgb((byte)(opacity * 30), ink.R, ink.G, ink.B)), width * 0.35 + 1.2)
        {
            LineJoin = PenLineJoin.Round,
        };
        bleed.Freeze();
        dc.DrawGeometry(null, bleed, outline);

        // Wet where the brush lands, drier (lighter) as it runs out of ink.
        double dryness = 0.18 + rng.NextDouble() * 0.12;
        var fill = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = start,
            EndPoint = end,
            GradientStops =
            {
                new GradientStop(WithAlpha(ink, opacity), 0),
                new GradientStop(WithAlpha(ink, opacity * (1 - dryness * 0.3)), 0.5),
                new GradientStop(WithAlpha(ink, opacity * (1 - dryness)), 1),
            },
        };
        fill.Freeze();
        dc.DrawGeometry(fill, null, outline);

        // Heavy strokes run dry towards the end and the paper shows through ("flying white").
        if (width >= 5)
            DrawDryStreaks(dc, start, end, width, rng);
    }

    public static Geometry StrokeOutline(Point start, Point end, double width, Random rng)
    {
        Vector along = end - start;
        double length = along.Length;
        if (length < 1e-6)
            return Geometry.Empty;
        along /= length;
        var normal = new Vector(-along.Y, along.X);

        int segments = Math.Max(12, (int)(length / 5));

        // Slow drift of the hand: two low-frequency waves, a pixel or two at most.
        double driftAmp = Math.Min(1.6, width * 0.22 + length * 0.0012);
        double f1 = 0.5 + rng.NextDouble() * 0.8, p1 = rng.NextDouble() * Math.Tau;
        double f2 = 1.8 + rng.NextDouble() * 1.6, p2 = rng.NextDouble() * Math.Tau;
        double pressPhase = rng.NextDouble() * Math.Tau;

        double[] edgeLeft = SmoothNoise(segments + 1, rng, 0.10);
        double[] edgeRight = SmoothNoise(segments + 1, rng, 0.10);

        // The landing press and the lift-off taper are sized in pixels, not as a fraction of length.
        double landAt = width * (1.2 + rng.NextDouble() * 0.8);
        double landSpread = width * 2.4;
        double liftLength = Math.Max(width * 9, length * 0.18);
        double liftTo = 0.22 + rng.NextDouble() * 0.15;
        double f3 = 2.5 + rng.NextDouble() * 2.5, p3 = rng.NextDouble() * Math.Tau;

        var left = new Point[segments + 1];
        var right = new Point[segments + 1];
        double startWidth = 0, endWidth = 0;

        for (int i = 0; i <= segments; i++)
        {
            double t = i / (double)segments;
            double s = t * length;

            double drift = driftAmp * (0.7 * Math.Sin(t * f1 * Math.Tau + p1) + 0.3 * Math.Sin(t * f2 * Math.Tau + p2));

            double landing = 1 + 0.18 * Math.Exp(-Math.Pow((s - landAt) / landSpread, 2));
            double lift = s > length - liftLength ? 1 - (1 - liftTo) * Math.Pow((s - (length - liftLength)) / liftLength, 1.4) : 1;
            double pressure = 1 + 0.08 * Math.Sin(t * 5 + pressPhase) + 0.05 * Math.Sin(t * f3 * Math.Tau + p3);
            double w = width * landing * lift * pressure;

            Point c = start + along * s + normal * drift;
            left[i] = c + normal * (w / 2 * (1 + edgeLeft[i]));
            right[i] = c - normal * (w / 2 * (1 + edgeRight[i]));

            if (i == 0) startWidth = w;
            if (i == segments) endWidth = w;
        }

        // The brush enters at a slant from the upper left: a pointed "toe" on that side of the
        // start instead of a round cap, which reads as a brush rather than a marker.
        var upLeft = new Vector(-1, -1);
        Vector toeSide = Vector.Multiply(normal, upLeft) > 0 ? normal : -normal;
        Point toe = start - along * (startWidth * 0.55) + toeSide * (startWidth * 0.45);
        Point heel = start + along * (startWidth * 0.15) - toeSide * (startWidth * 0.5);

        var geometry = new StreamGeometry { FillRule = FillRule.Nonzero };
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(left[0], isFilled: true, isClosed: true);
            ctx.PolyLineTo(left[1..], isStroked: true, isSmoothJoin: true);
            ctx.ArcTo(right[^1], new Size(endWidth / 2, endWidth / 2), 0, false, SweepDirection.Counterclockwise, true, true);
            Array.Reverse(right);
            ctx.PolyLineTo(right[1..], isStroked: true, isSmoothJoin: true);
            // We are now at the start on the right-hand (-normal) side. Curve round the entry
            // through heel and toe, in whichever order puts the toe on its own side, back to left[0].
            (Point nearSide, Point farSide) = toeSide == normal ? (heel, toe) : (toe, heel);
            ctx.QuadraticBezierTo(nearSide, Midpoint(nearSide, farSide), true, true);
            ctx.QuadraticBezierTo(farSide, left[0], true, true);
        }
        geometry.Freeze();
        return geometry;
    }

    private static Point Midpoint(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static Color WithAlpha(Color c, double opacity) =>
        Color.FromArgb((byte)Math.Clamp(opacity * 255, 0, 255), c.R, c.G, c.B);

    private static void DrawDryStreaks(DrawingContext dc, Point start, Point end, double width, Random rng)
    {
        Vector along = end - start;
        double length = along.Length;
        along /= length;
        var normal = new Vector(-along.Y, along.X);

        int count = 1 + rng.Next(3);
        for (int k = 0; k < count; k++)
        {
            double from = 0.55 + rng.NextDouble() * 0.35;
            double offset = (rng.NextDouble() - 0.5) * width * 0.55;
            double streakWidth = width * (0.06 + rng.NextDouble() * 0.08);
            Point a = start + along * (length * from) + normal * offset;
            Point b = end - along * (rng.NextDouble() * width) + normal * offset;

            var paper = new SolidColorBrush(Color.FromArgb((byte)(90 + rng.Next(70)), 0xF4, 0xEE, 0xE0));
            paper.Freeze();
            dc.DrawGeometry(paper, null, StrokeOutline(a, b, streakWidth, rng));
        }
    }

    /// <summary>Random values in [-amplitude, amplitude], smoothed so neighbours agree.</summary>
    private static double[] SmoothNoise(int count, Random rng, double amplitude)
    {
        var raw = new double[count];
        for (int i = 0; i < count; i++)
            raw[i] = (rng.NextDouble() * 2 - 1) * amplitude;

        var smooth = new double[count];
        for (int i = 0; i < count; i++)
        {
            double a = raw[Math.Max(0, i - 1)], b = raw[i], c = raw[Math.Min(count - 1, i + 1)];
            smooth[i] = (a + 2 * b + c) / 4;
        }
        return smooth;
    }
}
