using System.Windows;
using System.Windows.Media;
using SudokuSensei.Core;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// An ensō: the single open brush circle of Zen calligraphy, in vermilion, drawn around a cell to
/// point at it. It starts heavy at the lower left, sweeps clockwise, and lifts off with a small
/// gap, spiralling slightly outward so the tail passes the start.
/// </summary>
public static class EnsoPainter
{
    private const double StartDegrees = 160;   // lower left (angles run clockwise on screen)
    private const double SweepDegrees = 335;

    public static Drawing Paint(BoardLayout layout, int index, int seed)
    {
        var rng = new Random(unchecked(seed * 104_729 + index));
        Rect cell = layout.CellRect(index / Grid.Size, index % Grid.Size);
        Point centre = Centre(cell);
        // Wide enough to pass outside the corner pencil marks (about 0.39 cells from the centre)
        // rather than over them; it may brush the grid lines, as a circle drawn by hand would.
        double radius = cell.Width * 0.56;
        double wobblePhase = rng.NextDouble() * Math.Tau;

        const int count = 30;
        var points = new Point[count + 1];
        for (int k = 0; k <= count; k++)
        {
            double t = k / (double)count;
            double angle = (StartDegrees + SweepDegrees * t) * Math.PI / 180;
            double r = radius * (1 + 0.03 * Math.Sin(2 * angle + wobblePhase) - 0.04 + 0.08 * t);
            points[k] = centre + new Vector(Math.Cos(angle), Math.Sin(angle)) * r;
        }

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
            InkBrush.DrawCurve(dc, points, cell.Width * 0.075, DigitPainter.Shu, 0.88, rng);
        group.Freeze();
        return group;
    }

    /// <summary>
    /// A wedge from the cell's centre covering the first <paramref name="progress"/> of the sweep:
    /// clip the finished ensō with it to show the brush partway round.
    /// </summary>
    public static Geometry RevealClip(BoardLayout layout, int index, double progress)
    {
        Rect cell = layout.CellRect(index / Grid.Size, index % Grid.Size);
        Point centre = Centre(cell);
        double reach = cell.Width * 1.2;

        // Start a little before the stroke so its slanted entry is not cut off.
        double from = StartDegrees - 15;
        double to = StartDegrees + (SweepDegrees + 20) * Math.Clamp(progress, 0, 1);

        var figure = new PathFigure { StartPoint = centre, IsClosed = true, IsFilled = true };
        for (double a = from; a < to; a += 6)
            figure.Segments.Add(new LineSegment(Around(centre, reach, a), false));
        figure.Segments.Add(new LineSegment(Around(centre, reach, to), false));

        var geometry = new PathGeometry(new[] { figure });
        geometry.Freeze();
        return geometry;
    }

    private static Point Centre(Rect cell) => new(cell.X + cell.Width / 2, cell.Y + cell.Height / 2);

    private static Point Around(Point centre, double radius, double degrees)
    {
        double a = degrees * Math.PI / 180;
        return centre + new Vector(Math.Cos(a), Math.Sin(a)) * radius;
    }
}
