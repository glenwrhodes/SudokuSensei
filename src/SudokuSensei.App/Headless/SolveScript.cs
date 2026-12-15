using SudokuSensei.Core;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films the brute-force solver working through the puzzle on the board. Guesses appear in light
/// ink and vanish when it backs up. The solver takes far more steps than there are frames, so each
/// frame shows the board after an evenly spaced number of steps; the last solving frame is the
/// solved board, which is then held.
/// </summary>
internal static class SolveScript
{
    public const double SolveSeconds = 12;
    public const double HoldSeconds = 2;

    public static string Run(Stage stage, FrameWriter writer)
    {
        var board = stage.View.Board;
        Grid puzzle = board.Puzzle ?? throw new InvalidOperationException("The board has no puzzle.");

        var steps = new List<SolverStep>();
        Grid solution = BruteSolver.Solve(puzzle, steps.Add)
            ?? throw new InvalidOperationException("The puzzle has no solution.");

        int frames = (int)Math.Round(SolveSeconds * FrameWriter.Fps);
        var entries = new Grid();
        board.Entries = entries;

        int applied = 0;
        for (int k = 0; k < frames; k++)
        {
            // The first frame is the bare puzzle and the last is the finished solve. If there are
            // fewer steps than frames, a step simply stays on screen for several frames.
            int target = (int)((long)k * steps.Count / (frames - 1));
            while (applied < target)
            {
                SolverStep step = steps[applied++];
                entries[step.Index] = step.Digit;
            }

            board.Entries = entries; // same grid, changed in place; this marks the board for redrawing
            writer.Write(stage.Render());
        }

        if (entries.ToString() != Merge(puzzle, solution))
            throw new InvalidOperationException("The last solving frame does not show the solution.");

        writer.Hold((int)Math.Round(HoldSeconds * FrameWriter.Fps));

        int removals = steps.Count(s => s.IsRemoval);
        return $"solver took {steps.Count} steps ({removals} guesses wiped), {frames} solving frames + {HoldSeconds:0} s hold";
    }

    /// <summary>The solution's digits in the puzzle's empty cells only, which is what Entries should end as.</summary>
    private static string Merge(Grid puzzle, Grid solution)
    {
        var expected = new Grid();
        for (int i = 0; i < Grid.CellCount; i++)
            if (puzzle[i] == 0)
                expected[i] = solution[i];
        return expected.ToString();
    }
}
