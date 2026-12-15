using System.Windows;
using System.Windows.Media;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// A soft wash of diluted ink over a row, column or box: an even tint over the unit's cells with
/// gently wavering edges, slightly darker at the rim where a wash pools as it dries, and wetter
/// at one end than the other.
/// </summary>
public static class WashPainter
{
    /// <summary>Diluted ink with a little indigo in it, so it reads as a tint rather than dirt.</summary>
    private static readonly Color Wash = Color.FromRgb(0x3A, 0x45, 0x5C);

    /// <summary>A warm vermilion-ochre for lighting up individual cells, distinct from the unit wash.</summary>
    private static readonly Color Glow = Color.FromRgb(0xD0, 0x6A, 0x3C);

    /// <summary>A cool wash over a whole row, column or box: where the reasoning looks.</summary>
    public static Drawing Paint(BoardLayout layout, Unit unit, int seed)
    {
        var rng = new Random(unchecked(seed * 6_151 + (int)unit.Kind * 31 + unit.Number));
        Rect area = Bounds(layout, unit);
        area.Inflate(-layout.Cell * 0.07, -layout.Cell * 0.07);
        return PaintArea(area, layout.Cell, Wash, 40, 30, 26, rng);
    }

    /// <summary>A warm wash over one cell: the cells a step is built on, such as a pair.</summary>
    public static Drawing PaintCell(BoardLayout layout, int index, int seed)
    {
        var rng = new Random(unchecked(seed * 4_391 + index));
        Rect area = layout.CellRect(index / Grid.Size, index % Grid.Size);
        area.Inflate(-layout.Cell * 0.09, -layout.Cell * 0.09);
        return PaintArea(area, layout.Cell, Glow, 62, 46, 40, rng);
    }

    /// <summary>
    /// The selected cell: a cool wash with a firmer rim, so it is clear where a typed digit will go
    /// without hiding the digit itself.
    /// </summary>
    public static Drawing PaintSelection(BoardLayout layout, int index, int seed)
    {
        var rng = new Random(unchecked(seed * 8_111 + index));
        Rect area = layout.CellRect(index / Grid.Size, index % Grid.Size);
        area.Inflate(-layout.Cell * 0.06, -layout.Cell * 0.06);
        return PaintArea(area, layout.Cell, Wash, 16, 12, 96, rng);
    }

    private static Drawing PaintArea(Rect area, double cell, Color wash, byte wetAlpha, byte dryAlpha, byte rimAlpha, Random rng)
    {
        Geometry outline = WaveringOutline(area, cell, rng);

        // Wet where the brush started, drier where it finished.
        bool across = area.Width >= area.Height;
        var fill = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.Absolute,
            StartPoint = area.TopLeft,
            EndPoint = across ? area.TopRight : area.BottomLeft,
            GradientStops =
            {
                new GradientStop(Color.FromArgb(wetAlpha, wash.R, wash.G, wash.B), 0),
                new GradientStop(Color.FromArgb(dryAlpha, wash.R, wash.G, wash.B), 1),
            },
        };
        fill.Freeze();

        var rim = new Pen(new SolidColorBrush(Color.FromArgb(rimAlpha, wash.R, wash.G, wash.B)), cell * 0.035) { LineJoin = PenLineJoin.Round };
        rim.Freeze();

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
        {
            dc.DrawGeometry(fill, null, outline);
            dc.DrawGeometry(null, rim, outline);
        }
        group.Freeze();
        return group;
    }

    private static Rect Bounds(BoardLayout layout, Unit unit)
    {
        double cell = layout.Cell;
        Rect g = layout.Grid;
        return unit.Kind switch
        {
            UnitKind.Row => new Rect(g.Left, g.Top + unit.Number * cell, g.Width, cell),
            UnitKind.Column => new Rect(g.Left + unit.Number * cell, g.Top, cell, g.Height),
            _ => new Rect(g.Left + unit.Number % 3 * 3 * cell, g.Top + unit.Number / 3 * 3 * cell, 3 * cell, 3 * cell),
        };
    }

    /// <summary>The rectangle's edges, each wandering in and out by a few percent of a cell, with rounded corners.</summary>
    private static Geometry WaveringOutline(Rect r, double cell, Random rng)
    {
        double step = cell * 0.12;
        double amplitude = cell * 0.035;
        double corner = cell * 0.18;
        var points = new List<Point>();

        void Edge(Point from, Point to, Vector outward)
        {
            double length = (to - from).Length;
            int n = Math.Max(2, (int)(length / step));
            double phase = rng.NextDouble() * Math.Tau, freq = 1.5 + rng.NextDouble() * 2;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)n;
                double wave = Math.Sin(t * freq * Math.Tau + phase) * 0.7 + (rng.NextDouble() - 0.5) * 0.6;
                points.Add(from + (to - from) * t + outward * (wave * amplitude));
            }
        }

        // Each edge stops short of the corners; the rounded corners join them.
        Edge(new Point(r.Left + corner, r.Top), new Point(r.Right - corner, r.Top), new Vector(0, -1));
        Edge(new Point(r.Right, r.Top + corner), new Point(r.Right, r.Bottom - corner), new Vector(1, 0));
        Edge(new Point(r.Right - corner, r.Bottom), new Point(r.Left + corner, r.Bottom), new Vector(0, 1));
        Edge(new Point(r.Left, r.Bottom - corner), new Point(r.Left, r.Top + corner), new Vector(-1, 0));

        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(points[0], isFilled: true, isClosed: true);
            ctx.PolyBezierTo(SmoothThrough(points), isStroked: true, isSmoothJoin: true);
        }
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Cubic Bézier control points for a smooth closed curve through the points (Catmull-Rom).</summary>
    private static IList<Point> SmoothThrough(IReadOnlyList<Point> p)
    {
        int n = p.Count;
        var result = new List<Point>(n * 3);
        for (int i = 0; i < n; i++)
        {
            Point p0 = p[(i - 1 + n) % n], p1 = p[i], p2 = p[(i + 1) % n], p3 = p[(i + 2) % n];
            result.Add(p1 + (p2 - p0) / 6);
            result.Add(p2 - (p3 - p1) / 6);
            result.Add(p2);
        }
        return result;
    }
}
