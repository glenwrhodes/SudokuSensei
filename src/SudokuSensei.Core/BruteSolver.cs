namespace SudokuSensei.Core;

/// <summary>One move of the brute-force solver: a digit written into a cell, or a guess wiped away.</summary>
public readonly record struct SolverStep(int Index, int Digit)
{
    /// <summary>True when the solver backed up and erased this cell (Digit is 0).</summary>
    public bool IsRemoval => Digit == 0;
}

/// <summary>
/// Plain backtracking. It fills the empty cells in reading order, trying 1-9 in each, and backs
/// up to the previous cell when a cell has no digit left that fits. No human techniques: this is
/// the referee that says whether a puzzle has a solution and whether it is the only one.
/// </summary>
public static class BruteSolver
{
    /// <summary>The first solution found, or null if the puzzle has none.</summary>
    public static Grid? Solve(Grid puzzle) => Solve(puzzle, onStep: null);

    /// <summary>
    /// As <see cref="Solve(Grid)"/>, reporting every digit written and every guess erased along
    /// the way, in order. Replaying the steps onto the puzzle reproduces the search.
    /// </summary>
    public static Grid? Solve(Grid puzzle, Action<SolverStep>? onStep)
    {
        Grid? first = null;
        Search(puzzle, limit: 1, solution => first = solution, onStep);
        return first;
    }

    /// <summary>
    /// Counts solutions, stopping as soon as it reaches <paramref name="limit"/>. With the default
    /// of 2 the answer is 0 (no solution), 1 (unique) or 2 (more than one).
    /// </summary>
    public static int CountSolutions(Grid puzzle, int limit = 2)
    {
        if (limit < 1)
            throw new ArgumentOutOfRangeException(nameof(limit), limit, "The limit must be at least 1.");
        return Search(puzzle, limit, onSolution: null, onStep: null);
    }

    private static int Search(Grid puzzle, int limit, Action<Grid>? onSolution, Action<SolverStep>? onStep)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        var grid = puzzle.Clone();

        // Bit d is set when digit d is already used in that row, column or box.
        var rows = new int[9];
        var cols = new int[9];
        var boxes = new int[9];
        var empties = new List<int>();

        for (int i = 0; i < Grid.CellCount; i++)
        {
            int v = grid[i];
            if (v == 0)
            {
                empties.Add(i);
                continue;
            }

            int bit = 1 << v;
            int r = i / 9, c = i % 9, b = BoxOf(i);
            if (((rows[r] | cols[c] | boxes[b]) & bit) != 0)
                return 0; // the givens already clash
            rows[r] |= bit;
            cols[c] |= bit;
            boxes[b] |= bit;
        }

        int count = 0;
        int p = 0; // position in the list of empty cells
        int n = empties.Count;

        while (true)
        {
            if (p == n)
            {
                count++;
                onSolution?.Invoke(grid.Clone());
                if (count >= limit)
                    return count;

                // Keep looking: back up into the last cell and carry on with its next digit.
                p--;
                if (p < 0)
                    return count; // no empty cells at all: the one full grid is the only solution
                continue;
            }

            int cell = empties[p];
            int row = cell / 9, col = cell % 9, box = BoxOf(cell);

            // Lift whatever digit is in this cell, then look for the next one that fits.
            int current = grid[cell];
            if (current != 0)
            {
                int mask = ~(1 << current);
                rows[row] &= mask;
                cols[col] &= mask;
                boxes[box] &= mask;
            }

            int used = rows[row] | cols[col] | boxes[box];
            int next = 0;
            for (int d = current + 1; d <= 9; d++)
            {
                if ((used & (1 << d)) == 0)
                {
                    next = d;
                    break;
                }
            }

            if (next != 0)
            {
                grid[cell] = next;
                int bit = 1 << next;
                rows[row] |= bit;
                cols[col] |= bit;
                boxes[box] |= bit;
                onStep?.Invoke(new SolverStep(cell, next));
                p++;
            }
            else
            {
                // Dead end: wipe this cell and back up.
                grid[cell] = 0;
                if (current != 0)
                    onStep?.Invoke(new SolverStep(cell, 0));
                p--;
                if (p < 0)
                    return count;
            }
        }
    }

    private static int BoxOf(int index) => index / 27 * 3 + index % 9 / 3;
}
