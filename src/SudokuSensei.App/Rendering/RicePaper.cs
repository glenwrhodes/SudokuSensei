using System.Windows;
using System.Windows.Media;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// A sheet of washi / rice paper: deckled edges, a soft shadow, mottled tone and visible fibres.
/// </summary>
public static class RicePaper
{
    public static readonly Color Paper = Color.FromRgb(0xF4, 0xEE, 0xE0);
    private static readonly Color Fibre = Color.FromRgb(0x8E, 0x7C, 0x5C);
    private static readonly Color Mottle = Color.FromRgb(0xC8, 0xB5, 0x8C);

    public static void Draw(DrawingContext dc, Rect sheet, Random rng)
    {
        Geometry outline = DeckledOutline(sheet, rng);

        // Shadow: a couple of offset, very faint copies of the sheet.
        foreach ((double dx, double dy, byte alpha) in new[] { (7.0, 9.0, (byte)10), (4.0, 5.0, (byte)14), (1.5, 2.0, (byte)18) })
        {
            var shadow = outline.Clone();
            shadow.Transform = new TranslateTransform(dx, dy);
            var brush = new SolidColorBrush(Color.FromArgb(alpha, 0x3A, 0x2E, 0x1C));
            brush.Freeze();
            dc.DrawGeometry(brush, null, shadow);
        }

        var paperBrush = new SolidColorBrush(Paper);
        paperBrush.Freeze();
        dc.DrawGeometry(paperBrush, null, outline);

        dc.PushClip(outline);
        DrawMottles(dc, sheet, rng);
        DrawFibres(dc, sheet, rng);
        dc.Pop();
    }

    private static Geometry DeckledOutline(Rect r, Random rng)
    {
        const double step = 4;
        var points = new List<Point>();

        void Edge(Point from, Point to, Vector outward)
        {
            double length = (to - from).Length;
            int n = Math.Max(2, (int)(length / step));
            double wander = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)n;
                // A slow random walk plus fine tearing.
                wander = Math.Clamp(wander + (rng.NextDouble() - 0.5) * 0.9, -2.2, 2.2);
                double tear = (rng.NextDouble() - 0.5) * 1.4;
                points.Add(from + (to - from) * t + outward * (wander + tear));
            }
        }

        Edge(r.TopLeft, r.TopRight, new Vector(0, -1));
        Edge(r.TopRight, r.BottomRight, new Vector(1, 0));
        Edge(r.BottomRight, r.BottomLeft, new Vector(0, 1));
        Edge(r.BottomLeft, r.TopLeft, new Vector(-1, 0));

        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(points[0], isFilled: true, isClosed: true);
            ctx.PolyLineTo(points.Skip(1).ToList(), isStroked: false, isSmoothJoin: false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static void DrawMottles(DrawingContext dc, Rect r, Random rng)
    {
        int count = (int)(r.Width * r.Height / 30000) + 6;
        for (int i = 0; i < count; i++)
        {
            var centre = new Point(r.Left + rng.NextDouble() * r.Width, r.Top + rng.NextDouble() * r.Height);
            double radius = 40 + rng.NextDouble() * 140;
            byte alpha = (byte)(8 + rng.Next(12));

            var brush = new RadialGradientBrush(Color.FromArgb(alpha, Mottle.R, Mottle.G, Mottle.B), Color.FromArgb(0, Mottle.R, Mottle.G, Mottle.B));
            brush.Freeze();
            dc.DrawEllipse(brush, null, centre, radius, radius * (0.6 + rng.NextDouble() * 0.8));
        }
    }

    private static void DrawFibres(DrawingContext dc, Rect r, Random rng)
    {
        // Fibres are batched into a few geometries by pen weight to keep draw calls low.
        const int buckets = 4;
        var geometries = new StreamGeometry[buckets];
        var contexts = new StreamGeometryContext[buckets];
        for (int b = 0; b < buckets; b++)
        {
            geometries[b] = new StreamGeometry();
            contexts[b] = geometries[b].Open();
        }

        void AddFibre(double minLength, double maxLength)
        {
            var start = new Point(r.Left + rng.NextDouble() * r.Width, r.Top + rng.NextDouble() * r.Height);
            double angle = rng.NextDouble() * Math.PI;
            double length = minLength + rng.NextDouble() * (maxLength - minLength);
            var dir = new Vector(Math.Cos(angle), Math.Sin(angle));
            var bend = new Vector(-dir.Y, dir.X) * ((rng.NextDouble() - 0.5) * length * 0.6);
            Point end = start + dir * length;
            Point control = start + dir * (length / 2) + bend;

            StreamGeometryContext ctx = contexts[rng.Next(buckets)];
            ctx.BeginFigure(start, isFilled: false, isClosed: false);
            ctx.QuadraticBezierTo(control, end, isStroked: true, isSmoothJoin: false);
        }

        int shortFibres = (int)(r.Width * r.Height / 650);
        for (int i = 0; i < shortFibres; i++)
            AddFibre(5, 30);

        int longFibres = (int)(r.Width * r.Height / 18000);
        for (int i = 0; i < longFibres; i++)
            AddFibre(40, 130);

        for (int b = 0; b < buckets; b++)
        {
            contexts[b].Close();
            geometries[b].Freeze();

            double thickness = 0.35 + b * 0.22;
            byte alpha = (byte)(34 - b * 6);
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(alpha, Fibre.R, Fibre.G, Fibre.B)), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
            };
            pen.Freeze();
            dc.DrawGeometry(null, pen, geometries[b]);
        }
    }
}
