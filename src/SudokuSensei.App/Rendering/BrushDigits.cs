using System.Windows;

namespace SudokuSensei.App.Rendering;

/// <summary>
/// The digits 1-9 as brush strokes, in the order a hand would paint them. Each stroke is a list of
/// points the brush passes through, in a box 0.6 wide and 1.0 tall (y down). Drawing these with
/// the ink brush keeps the digits in the same hand as the grid and needs no installed font.
/// </summary>
public static class BrushDigits
{
    public const double BoxWidth = 0.6;
    public const double BoxHeight = 1.0;

    private static Point P(double x, double y) => new(x, y);

    private static readonly Point[][][] Strokes =
    {
        // 0 is never drawn on a Sudoku board.
        Array.Empty<Point[]>(),

        // 1: a short flick, then the long downstroke.
        new[]
        {
            new[] { P(0.12, 0.22), P(0.33, 0.02) },
            new[] { P(0.33, 0.04), P(0.32, 0.5), P(0.31, 1.0) },
        },

        // 2: hook over the top and down the diagonal, then the base.
        new[]
        {
            new[] { P(0.06, 0.22), P(0.2, 0.04), P(0.42, 0.03), P(0.55, 0.2), P(0.48, 0.45), P(0.26, 0.72), P(0.04, 0.97) },
            new[] { P(0.04, 0.96), P(0.32, 0.95), P(0.6, 0.97) },
        },

        // 3: two bowls in one stroke.
        new[]
        {
            new[] { P(0.05, 0.13), P(0.27, 0.0), P(0.5, 0.1), P(0.47, 0.32), P(0.25, 0.46), P(0.51, 0.58), P(0.56, 0.8), P(0.33, 0.99), P(0.03, 0.9) },
        },

        // 4: diagonal, crossbar, then the upright.
        new[]
        {
            new[] { P(0.4, 0.0), P(0.2, 0.36), P(0.02, 0.68) },
            new[] { P(0.02, 0.67), P(0.32, 0.67), P(0.62, 0.66) },
            new[] { P(0.45, 0.28), P(0.45, 0.65), P(0.44, 1.0) },
        },

        // 5: the short downstroke, the belly, then the flag on top.
        new[]
        {
            new[] { P(0.13, 0.03), P(0.1, 0.45) },
            new[] { P(0.1, 0.45), P(0.3, 0.37), P(0.52, 0.48), P(0.57, 0.72), P(0.42, 0.95), P(0.18, 0.99), P(0.02, 0.88) },
            new[] { P(0.13, 0.03), P(0.35, 0.02), P(0.56, 0.02) },
        },

        // 6: down the back and round into the loop.
        new[]
        {
            new[] { P(0.52, 0.04), P(0.28, 0.16), P(0.1, 0.44), P(0.06, 0.72), P(0.2, 0.96), P(0.42, 0.97), P(0.56, 0.78), P(0.48, 0.56), P(0.28, 0.5), P(0.08, 0.62) },
        },

        // 7: top bar, then the long falling stroke.
        new[]
        {
            new[] { P(0.03, 0.04), P(0.3, 0.03), P(0.58, 0.04) },
            new[] { P(0.58, 0.04), P(0.42, 0.4), P(0.25, 1.0) },
        },

        // 8: one continuous figure-of-eight.
        new[]
        {
            new[]
            {
                P(0.52, 0.14), P(0.32, 0.01), P(0.1, 0.12), P(0.14, 0.33), P(0.32, 0.46), P(0.52, 0.62),
                P(0.5, 0.88), P(0.3, 0.99), P(0.08, 0.86), P(0.1, 0.64), P(0.3, 0.47), P(0.48, 0.32), P(0.5, 0.16),
            },
        },

        // 9: the head loop, then the tail.
        new[]
        {
            new[] { P(0.53, 0.18), P(0.36, 0.02), P(0.12, 0.06), P(0.05, 0.28), P(0.2, 0.45), P(0.44, 0.4), P(0.55, 0.22) },
            new[] { P(0.55, 0.12), P(0.55, 0.5), P(0.47, 0.8), P(0.3, 1.0) },
        },
    };

    public static IReadOnlyList<Point[]> For(int digit)
    {
        if (digit is < 1 or > 9)
            throw new ArgumentOutOfRangeException(nameof(digit), digit, "Only 1-9 are drawn.");
        return Strokes[digit];
    }
}
