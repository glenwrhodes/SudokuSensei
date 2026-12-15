using System.Windows;
using System.Windows.Media;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// Paints the whole board (paper sheet plus 9x9 ink grid) into a frozen Drawing.
/// </summary>
public static class BoardPainter
{
    /// <summary>Thin cell lines are diluted ink; box lines are dense sumi.</summary>
    private static readonly Color ThinInk = Color.FromRgb(0x3E, 0x3A, 0x33);

    public static Drawing Paint(Size size, int seed)
    {
        BoardLayout layout = BoardLayout.For(size);

        var group = new DrawingGroup();
        using (DrawingContext dc = group.Open())
        {
            RicePaper.Draw(dc, layout.Sheet, new Random(seed));
            DrawGrid(dc, layout, new Random(seed * 31 + 1));
        }
        group.Freeze();
        return group;
    }

    private static void DrawGrid(DrawingContext dc, BoardLayout layout, Random rng)
    {
        double cell = layout.Cell;
        double thin = Math.Max(1.4, cell * 0.032);
        double thick = Math.Max(3.5, cell * 0.085);

        // Thin lines first, then the heavy box lines over them, as a calligrapher would.
        foreach (bool heavy in new[] { false, true })
        {
            for (int i = 0; i <= 9; i++)
            {
                bool isBoxLine = i % 3 == 0;
                if (isBoxLine != heavy)
                    continue;

                double width = heavy ? thick : thin;
                Color ink = heavy ? InkBrush.Sumi : ThinInk;
                double opacity = heavy ? 0.93 : 0.82;

                // Horizontal strokes run left to right, vertical ones top to bottom.
                (Point a, Point b) = LineEnds(layout, i, horizontal: true, heavy, rng);
                InkBrush.Draw(dc, a, b, width * Vary(rng, 0.08), ink, opacity, rng);

                (a, b) = LineEnds(layout, i, horizontal: false, heavy, rng);
                InkBrush.Draw(dc, a, b, width * Vary(rng, 0.08), ink, opacity, rng);
            }
        }
    }

    private static (Point Start, Point End) LineEnds(BoardLayout layout, int index, bool horizontal, bool heavy, Random rng)
    {
        double cell = layout.Cell;
        Rect g = layout.Grid;

        // Heavy strokes overshoot the corners a little; thin ones stop near the frame.
        double over1 = heavy ? cell * (0.03 + rng.NextDouble() * 0.12) : cell * (-0.03 + rng.NextDouble() * 0.06);
        double over2 = heavy ? cell * (0.03 + rng.NextDouble() * 0.12) : cell * (-0.03 + rng.NextDouble() * 0.06);
        double jitter1 = (rng.NextDouble() - 0.5) * cell * 0.025;
        double jitter2 = (rng.NextDouble() - 0.5) * cell * 0.025;

        if (horizontal)
        {
            double y = g.Top + index * cell;
            return (new Point(g.Left - over1, y + jitter1), new Point(g.Right + over2, y + jitter2));
        }

        double x = g.Left + index * cell;
        return (new Point(x + jitter1, g.Top - over1), new Point(x + jitter2, g.Bottom + over2));
    }

    private static double Vary(Random rng, double amount) => 1 + (rng.NextDouble() * 2 - 1) * amount;
}

/// <summary>Where the paper sheet and the 9x9 grid sit inside the available area.</summary>
public readonly record struct BoardLayout(Rect Sheet, Rect Grid)
{
    public double Cell => Grid.Width / 9;

    public Rect CellRect(int row, int column) =>
        new(Grid.Left + column * Cell, Grid.Top + row * Cell, Cell, Cell);

    public static BoardLayout For(Size available)
    {
        double side = Math.Min(available.Width, available.Height);
        double sheetSide = side * 0.97;
        double gridSide = sheetSide * 0.86;
        var centre = new Point(available.Width / 2, available.Height / 2);

        var sheet = new Rect(centre.X - sheetSide / 2, centre.Y - sheetSide / 2, sheetSide, sheetSide);
        var grid = new Rect(centre.X - gridSide / 2, centre.Y - gridSide / 2, gridSide, gridSide);
        return new BoardLayout(sheet, grid);
    }
}
