using System.Windows;
using System.Windows.Media;
using SudokuSensei.Core;

namespace SudokuSensei.App.Rendering;

/// <summary>Which ink a digit is written in.</summary>
public enum DigitInk
{
    /// <summary>The puzzle's own digits: dense sumi.</summary>
    Given,

    /// <summary>Digits written in while solving: diluted, lighter ink (usuzumi).</summary>
    Guess,

    /// <summary>The red of a seal stamp, for drawing the eye to a digit.</summary>
    Vermilion,
}

/// <summary>Paints one digit in brush ink, centred in its cell.</summary>
public static class DigitPainter
{
    private static readonly Color Usuzumi = Color.FromRgb(0x5C, 0x57, 0x4E);
    public static readonly Color Shu = Color.FromRgb(0xB8, 0x32, 0x24);

    public static Drawing Paint(BoardLayout layout, int index, int digit, DigitInk ink, int seed)
    {
        // Each cell and digit gets its own seed, so a digit always looks the same in the same cell.
        var rng = new Random(unchecked(seed * 1_000_003 + index * 97 + digit));
        Rect cell = layout.CellRect(index / Grid.Size, index % Grid.Size);

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
        {
            (Color color, double opacity) = ink switch
            {
                DigitInk.Given => (InkBrush.Sumi, 0.92),
                DigitInk.Guess => (Usuzumi, 0.62),
                _ => (Shu, 0.9),
            };
            DrawDigit(dc, digit, cell, 0.56, 0.115, color, opacity, rng);
        }
        group.Freeze();
        return group;
    }

    /// <summary>
    /// A pencil mark: a small, light digit in its own spot of a 3x3 pattern inside the cell
    /// (1 top-left, 5 in the middle, 9 bottom-right), so each digit always sits in the same place.
    /// </summary>
    public static Drawing PaintMark(BoardLayout layout, int index, int digit, int seed)
    {
        var rng = new Random(unchecked(seed * 7_919 + index * 131 + digit * 17));
        Rect spot = MarkSpot(layout, index, digit);

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
            DrawDigit(dc, digit, spot, 0.7, 0.13, Usuzumi, 0.8, rng);
        group.Freeze();
        return group;
    }

    /// <summary>Where a pencil mark sits: its own ninth of the cell, inside a small margin.</summary>
    public static Rect MarkSpot(BoardLayout layout, int index, int digit)
    {
        Rect cell = layout.CellRect(index / Grid.Size, index % Grid.Size);
        double pad = cell.Width * 0.07;
        double sub = (cell.Width - 2 * pad) / 3;
        return new Rect(cell.X + pad + (digit - 1) % 3 * sub, cell.Y + pad + (digit - 1) / 3 * sub, sub, sub);
    }

    /// <summary>
    /// A quick vermilion slash through a pencil mark, from lower left to upper right, the way a
    /// solver strikes out a candidate.
    /// </summary>
    public static Drawing PaintStrike(BoardLayout layout, int index, int digit, int seed)
    {
        var rng = new Random(unchecked(seed * 3_571 + index * 59 + digit * 7));
        Rect spot = MarkSpot(layout, index, digit);
        var from = new Point(spot.Left + spot.Width * 0.02, spot.Bottom - spot.Height * 0.08);
        var to = new Point(spot.Right + spot.Width * 0.02, spot.Top + spot.Height * 0.1);

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
            InkBrush.Draw(dc, from, to, spot.Width * 0.16, Shu, 0.92, rng);
        group.Freeze();
        return group;
    }

    private static void DrawDigit(DrawingContext dc, int digit, Rect cell, double heightRatio, double weight, Color color, double opacity, Random rng)
    {
        double height = cell.Height * heightRatio * (0.97 + rng.NextDouble() * 0.06);
        double angle = (rng.NextDouble() - 0.5) * 5;          // a hand never writes perfectly upright
        var nudge = new Vector((rng.NextDouble() - 0.5) * cell.Width * 0.03, (rng.NextDouble() - 0.5) * cell.Height * 0.03);
        Point centre = new Point(cell.X + cell.Width / 2, cell.Y + cell.Height / 2) + nudge;

        var toCell = Matrix.Identity;
        toCell.Translate(-BrushDigits.BoxWidth / 2, -BrushDigits.BoxHeight / 2);
        toCell.Scale(height, height);
        toCell.Rotate(angle);
        toCell.Translate(centre.X, centre.Y);

        double width = height * weight;
        foreach (Point[] stroke in BrushDigits.For(digit))
        {
            Point[] points = stroke.Select(p => toCell.Transform(p)).ToArray();
            InkBrush.DrawCurve(dc, points, width * (0.95 + rng.NextDouble() * 0.1), color, opacity, rng);
        }
    }
}
