using System.Windows;
using System.Windows.Media;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// Builds sumi-e style brush strokes as filled outlines: a centre line (straight with a slight
/// hand drift, or a smooth curve), a width that swells where the brush lands and tapers where it
/// lifts, and slightly ragged edges where the ink meets the paper fibres.
/// </summary>
public static class InkBrush
{
    public static readonly Color Sumi = Color.FromRgb(0x1C, 0x1A, 0x17);

    /// <summary>Draws one straight stroke from <paramref name="start"/> to <paramref name="end"/>.</summary>
    public static void Draw(DrawingContext dc, Point start, Point end, double width, Color ink, double opacity, Random rng)
    {
        Geometry outline = StrokeOutline(start, end, width, rng);
        Fill(dc, outline, start, end, width, ink, opacity, rng);

        // Heavy strokes run dry towards the end and the paper shows through ("flying white").
        if (width >= 5)
            DrawDryStreaks(dc, start, end, width, rng);
    }

    /// <summary>Draws one curved stroke passing smoothly through <paramref name="through"/>.</summary>
    public static void DrawCurve(DrawingContext dc, IReadOnlyList<Point> through, double width, Color ink, double opacity, Random rng)
    {
        Point[] centre = CatmullRom(through, spacing: 1.2);
        Geometry outline = CurveOutline(centre, width, rng);
        // The ink dries along the stroke: wet at its first point, lighter towards its last.
        Fill(dc, outline, through[0], FarthestFrom(through[0], through), width, ink, opacity, rng);
    }

    private static void Fill(DrawingContext dc, Geometry outline, Point wet, Point dry, double width, Color ink, double opacity, Random rng)
    {
        // Ink wicking into the paper: two faint, narrow halos that fade outwards, so the edge
        // softens rather than reading as an outline.
        foreach ((double spread, double alpha) in new[] { (width * 0.16 + 0.9, 14.0), (width * 0.07 + 0.4, 22.0) })
        {
            var bleed = new Pen(new SolidColorBrush(WithAlpha(ink, opacity * alpha / 255)), spread)
            {
                LineJoin = PenLineJoin.Round,
            };
            bleed.Freeze();
            dc.DrawGeometry(null, bleed, outline);
        }

        double dryness = 0.18 + rng.NextDouble() * 0.12;
        var fill = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = wet,
            EndPoint = dry,
            GradientStops =
            {
                new GradientStop(WithAlpha(ink, opacity), 0),
                new GradientStop(WithAlpha(ink, opacity * (1 - dryness * 0.3)), 0.5),
                new GradientStop(WithAlpha(ink, opacity * (1 - dryness)), 1),
            },
        };
        fill.Freeze();
        dc.DrawGeometry(fill, null, outline);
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
        var shape = StrokeShape.Random(width, length, rng);

        var centre = new Point[segments + 1];
        var widths = new double[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            double t = i / (double)segments;
            double s = t * length;
            double drift = driftAmp * (0.7 * Math.Sin(t * f1 * Math.Tau + p1) + 0.3 * Math.Sin(t * f2 * Math.Tau + p2));
            double pressure = 1 + 0.08 * Math.Sin(t * 5 + pressPhase) + shape.Wobble(t);

            centre[i] = start + along * s + normal * drift;
            widths[i] = width * shape.Profile(s) * pressure;
        }

        return BuildOutline(centre, widths, edgeLeft, edgeRight);
    }

    private static Geometry CurveOutline(Point[] centre, double width, Random rng)
    {
        int n = centre.Length;
        var arc = new double[n];
        for (int i = 1; i < n; i++)
            arc[i] = arc[i - 1] + (centre[i] - centre[i - 1]).Length;
        double length = arc[^1];
        if (length < 1e-6)
            return Geometry.Empty;

        double pressPhase = rng.NextDouble() * Math.Tau;
        double[] edgeLeft = SmoothNoise(n, rng, 0.07);
        double[] edgeRight = SmoothNoise(n, rng, 0.07);
        var shape = StrokeShape.Random(width, length, rng);

        var widths = new double[n];
        for (int i = 0; i < n; i++)
        {
            double t = arc[i] / length;
            double pressure = 1 + 0.06 * Math.Sin(t * 4 + pressPhase) + shape.Wobble(t);
            widths[i] = width * shape.Profile(arc[i]) * pressure;
        }

        return BuildOutline(centre, widths, edgeLeft, edgeRight);
    }

    /// <summary>
    /// Turns a centre line plus a width at each point into a closed outline: one side forward,
    /// a round cap where the brush lifts, the other side back, and a slanted entry where it landed.
    /// </summary>
    private static Geometry BuildOutline(Point[] centre, double[] widths, double[] edgeLeft, double[] edgeRight)
    {
        int n = centre.Length;
        var left = new Point[n];
        var right = new Point[n];
        for (int i = 0; i < n; i++)
        {
            Vector tangent = centre[Math.Min(i + 1, n - 1)] - centre[Math.Max(i - 1, 0)];
            tangent.Normalize();
            var normal = new Vector(-tangent.Y, tangent.X);
            left[i] = centre[i] + normal * (widths[i] / 2 * (1 + edgeLeft[i]));
            right[i] = centre[i] - normal * (widths[i] / 2 * (1 + edgeRight[i]));
        }

        double startWidth = widths[0], endWidth = widths[^1];
        Vector along = centre[Math.Min(2, n - 1)] - centre[0];
        along.Normalize();
        var startNormal = new Vector(-along.Y, along.X);

        // The brush enters at a slant from the upper left: a pointed "toe" on that side of the
        // start instead of a round cap, which reads as a brush rather than a marker.
        Vector toeSide = Vector.Multiply(startNormal, new Vector(-1, -1)) > 0 ? startNormal : -startNormal;
        Point start = centre[0];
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
            (Point nearSide, Point farSide) = toeSide == startNormal ? (heel, toe) : (toe, heel);
            ctx.QuadraticBezierTo(nearSide, Midpoint(nearSide, farSide), true, true);
            ctx.QuadraticBezierTo(farSide, left[0], true, true);
        }
        geometry.Freeze();
        return geometry;
    }

    /// <summary>How the brush presses and lifts along one stroke.</summary>
    private readonly record struct StrokeShape(double Length, double LandAt, double LandSpread, double LiftLength, double LiftTo, double F3, double P3)
    {
        public static StrokeShape Random(double width, double length, Random rng)
        {
            // Sized in pixels, not as a fraction of length, but never more than part of a short stroke.
            double landAt = width * (1.2 + rng.NextDouble() * 0.8);
            double landSpread = width * 2.4;
            double liftLength = Math.Min(Math.Max(width * 9, length * 0.18), length * 0.4);
            double liftTo = 0.22 + rng.NextDouble() * 0.15;
            double f3 = 2.5 + rng.NextDouble() * 2.5, p3 = rng.NextDouble() * Math.Tau;
            return new StrokeShape(length, landAt, landSpread, liftLength, liftTo, f3, p3);
        }

        public double Profile(double s)
        {
            double landing = 1 + 0.18 * Math.Exp(-Math.Pow((s - LandAt) / LandSpread, 2));
            double lift = s > Length - LiftLength ? 1 - (1 - LiftTo) * Math.Pow((s - (Length - LiftLength)) / LiftLength, 1.4) : 1;
            return landing * lift;
        }

        public double Wobble(double t) => 0.05 * Math.Sin(t * F3 * Math.Tau + P3);
    }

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

    /// <summary>Samples a smooth Catmull-Rom curve through the points, roughly every <paramref name="spacing"/> pixels.</summary>
    private static Point[] CatmullRom(IReadOnlyList<Point> p, double spacing)
    {
        int n = p.Count;
        if (n < 2)
            throw new ArgumentException("A stroke needs at least two points.", nameof(p));

        var result = new List<Point>();
        for (int i = 0; i < n - 1; i++)
        {
            Point p1 = p[i], p2 = p[i + 1];
            Point p0 = i > 0 ? p[i - 1] : p1 + (p1 - p2);
            Point p3 = i + 2 < n ? p[i + 2] : p2 + (p2 - p1);

            int steps = Math.Max(2, (int)Math.Ceiling((p2 - p1).Length / spacing));
            for (int k = 0; k < steps; k++)
            {
                double t = k / (double)steps, t2 = t * t, t3 = t2 * t;
                double x = 0.5 * (2 * p1.X + (-p0.X + p2.X) * t + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 + (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);
                double y = 0.5 * (2 * p1.Y + (-p0.Y + p2.Y) * t + (2 * p0.Y - 5 * p1.Y + 4 * p2.Y - p3.Y) * t2 + (-p0.Y + 3 * p1.Y - 3 * p2.Y + p3.Y) * t3);
                result.Add(new Point(x, y));
            }
        }
        result.Add(p[^1]);
        return result.ToArray();
    }

    private static Point FarthestFrom(Point origin, IReadOnlyList<Point> points)
    {
        Point best = points[^1];
        double bestDistance = -1;
        foreach (Point q in points)
        {
            double d = (q - origin).LengthSquared;
            if (d > bestDistance) { bestDistance = d; best = q; }
        }
        return best;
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

    private static Point Midpoint(Point a, Point b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static Color WithAlpha(Color c, double opacity) =>
        Color.FromArgb((byte)Math.Clamp(opacity * 255, 0, 255), c.R, c.G, c.B);
}
