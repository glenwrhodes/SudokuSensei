using SudokuSensei.Core.Human;

namespace SudokuSensei.Core;

/// <summary>A generated puzzle and the one solution it has.</summary>
public sealed record GeneratedPuzzle(int Seed, Grid Puzzle, Grid Solution);

/// <summary>
/// One attempt to remove a symmetric pair of clues. <see cref="Kept"/> is true when removing them
/// would have left more than one solution, so they were put back. For the centre cell,
/// <see cref="First"/> and <see cref="Second"/> are the same cell.
/// </summary>
public readonly record struct GeneratorStep(int First, int Second, bool Kept);

/// <summary>A puzzle the sensei can explain, with its grade and how many candidates it took to find.</summary>
public sealed record GradedPuzzle(GeneratedPuzzle Generated, Difficulty Difficulty, int Attempts, IReadOnlyList<Step> Steps);

/// <summary>One candidate the generator graded: its grade, or null when the human solver got stuck and it was thrown away.</summary>
public sealed record GradedCandidate(int Attempt, GeneratedPuzzle Generated, HumanSolveResult Solve)
{
    public Difficulty? Grade => Solve.Grade;
}

/// <summary>
/// Makes puzzles with exactly one solution. It fills a random solved grid, then tries removing
/// clues in pairs that mirror each other through the centre (so the puzzle has 180-degree
/// symmetry), keeping a removal only if the puzzle still has exactly one solution.
/// The same seed always gives the same puzzle.
/// </summary>
public static class Generator
{
    public const int MaxAttempts = 100;

    /// <summary>
    /// A puzzle the sensei can explain from start to finish. Each candidate is solved with the
    /// human techniques; one that gets stuck is thrown away and the next is tried. The first
    /// candidate is exactly <see cref="Generate"/>(seed), so a seed that was already explainable
    /// gives the same puzzle as before; later candidates use seeds derived from it.
    /// </summary>
    public static GradedPuzzle GenerateExplainable(int seed, Action<GradedCandidate>? onCandidate = null) =>
        Search(seed, wanted: null, MaxAttempts, onCandidate);

    /// <summary>
    /// As <see cref="GenerateExplainable(int, Action{GradedCandidate}?)"/>, but keeps drawing
    /// candidates until one has exactly the wanted grade. About 1 candidate in 14 grades Medium
    /// and 1 in 35 grades Hard, so this allows many more attempts.
    /// </summary>
    public static GradedPuzzle GenerateExplainable(int seed, Difficulty wanted, Action<GradedCandidate>? onCandidate = null) =>
        Search(seed, wanted, MaxAttemptsForGrade, onCandidate);

    public const int MaxAttemptsForGrade = 2_000;

    private static GradedPuzzle Search(int seed, Difficulty? wanted, int maxAttempts, Action<GradedCandidate>? onCandidate)
    {
        var solver = new HumanSolver();
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            GeneratedPuzzle candidate = Generate(CandidateSeed(seed, attempt));
            HumanSolveResult solve = solver.Solve(candidate.Puzzle);
            onCandidate?.Invoke(new GradedCandidate(attempt, candidate, solve));

            if (solve.Grade is { } grade && (wanted is null || grade == wanted))
                return new GradedPuzzle(candidate, grade, attempt, solve.Steps);
        }

        // Not expected: roughly nine in ten candidates are explainable, and one in 35 is Hard.
        string what = wanted is null ? "explainable" : wanted.ToString()!;
        throw new InvalidOperationException($"No {what} puzzle in {maxAttempts} candidates from seed {seed}.");
    }

    /// <summary>The seed for the n-th candidate: the seed itself first, then ones derived from it.</summary>
    public static int CandidateSeed(int seed, int attempt) =>
        attempt == 1 ? seed : unchecked(seed * 1_000_003 + attempt * 7_919);

    public static GeneratedPuzzle Generate(int seed, Action<GeneratorStep>? onStep = null)
    {
        var rng = new Random(seed);
        Grid solution = RandomSolvedGrid(rng);
        Grid puzzle = solution.Clone();

        // Every cell paired with its mirror through the centre: 40 pairs plus the centre itself.
        var pairs = new List<(int First, int Second)>();
        for (int i = 0; i <= Grid.CellCount / 2; i++)
            pairs.Add((i, Grid.CellCount - 1 - i));
        Shuffle(pairs, rng);

        foreach ((int first, int second) in pairs)
        {
            int a = puzzle[first], b = puzzle[second];
            puzzle[first] = 0;
            puzzle[second] = 0;

            // One pass is enough: taking more clues away can only add solutions, so a pair that
            // has to stay now would still have to stay at the end.
            bool kept = BruteSolver.CountSolutions(puzzle) != 1;
            if (kept)
            {
                puzzle[first] = a;
                puzzle[second] = b;
            }
            onStep?.Invoke(new GeneratorStep(first, second, kept));
        }

        return new GeneratedPuzzle(seed, puzzle, solution);
    }

    /// <summary>Backtracking over all 81 cells with the digits tried in a random order at each cell.</summary>
    private static Grid RandomSolvedGrid(Random rng)
    {
        var grid = new Grid();
        if (!Fill(grid, 0, rng))
            throw new InvalidOperationException("Could not fill an empty grid."); // cannot happen
        return grid;
    }

    private static bool Fill(Grid grid, int index, Random rng)
    {
        if (index == Grid.CellCount)
            return true;

        int[] digits = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Shuffle(digits, rng);
        foreach (int d in digits)
        {
            if (!Fits(grid, index, d))
                continue;
            grid[index] = d;
            if (Fill(grid, index + 1, rng))
                return true;
        }
        grid[index] = 0;
        return false;
    }

    private static bool Fits(Grid grid, int index, int digit)
    {
        int row = index / 9, col = index % 9;
        int boxRow = row / 3 * 3, boxCol = col / 3 * 3;
        for (int k = 0; k < 9; k++)
        {
            if (grid[row, k] == digit || grid[k, col] == digit)
                return false;
            if (grid[boxRow + k / 3, boxCol + k % 3] == digit)
                return false;
        }
        return true;
    }

    private static void Shuffle<T>(IList<T> items, Random rng)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
