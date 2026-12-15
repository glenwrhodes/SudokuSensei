using System.Windows;
using System.Windows.Media;
using SudokuSensei.Core;

namespace SudokuSensei.App.Rendering;

/// <summary>Paints a grid's digits in brush ink, each centred in its cell.</summary>
public static class DigitPainter
{
    public static Drawing Paint(Size size, Grid grid, int seed)
    {
        BoardLayout layout = BoardLayout.For(size);

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
        {
            for (int row = 0; row < Grid.Size; row++)
            {
                for (int col = 0; col < Grid.Size; col++)
                {
                    int digit = grid[row, col];
                    if (digit == 0)
                        continue;

                    // Each cell gets its own seed, so a digit looks the same whatever else changes.
                    var rng = new Random(unchecked(seed * 1_000_003 + Grid.IndexOf(row, col) * 97 + digit));
                    DrawDigit(dc, digit, layout.CellRect(row, col), rng);
                }
            }
        }
        group.Freeze();
        return group;
    }

    private static void DrawDigit(DrawingContext dc, int digit, Rect cell, Random rng)
    {
        double height = cell.Height * 0.56 * (0.97 + rng.NextDouble() * 0.06);
        double angle = (rng.NextDouble() - 0.5) * 5;          // a hand never writes perfectly upright
        var nudge = new Vector((rng.NextDouble() - 0.5) * cell.Width * 0.03, (rng.NextDouble() - 0.5) * cell.Height * 0.03);
        Point centre = new Point(cell.X + cell.Width / 2, cell.Y + cell.Height / 2) + nudge;

        var toCell = Matrix.Identity;
        toCell.Translate(-BrushDigits.BoxWidth / 2, -BrushDigits.BoxHeight / 2);
        toCell.Scale(height, height);
        toCell.Rotate(angle);
        toCell.Translate(centre.X, centre.Y);

        double width = height * 0.115;
        foreach (Point[] stroke in BrushDigits.For(digit))
        {
            Point[] points = stroke.Select(p => toCell.Transform(p)).ToArray();
            InkBrush.DrawCurve(dc, points, width * (0.95 + rng.NextDouble() * 0.1), InkBrush.Sumi, 0.92, rng);
        }
    }
}
