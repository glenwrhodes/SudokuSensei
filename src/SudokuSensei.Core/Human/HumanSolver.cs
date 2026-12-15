namespace SudokuSensei.Core.Human;

/// <summary>The steps a human solve took, and where it ended up.</summary>
/// <param name="Hardest">The hardest technique any step used (Easy if there were no steps).</param>
public sealed record HumanSolveResult(Grid Grid, IReadOnlyList<Step> Steps, Difficulty Hardest)
{
    /// <summary>False when the techniques ran out before the grid was full.</summary>
    public bool Solved => Grid.FilledCount == Grid.CellCount;

    /// <summary>
    /// The puzzle's grade: the hardest technique it needed, or null if the techniques ran out
    /// before it was solved (a puzzle the sensei cannot explain).
    /// </summary>
    public Difficulty? Grade => Solved ? Hardest : null;
}

/// <summary>
/// Solves the way a person does: tries its techniques from easiest to hardest and takes the
/// first step any of them finds, so every step is the simplest one available.
/// </summary>
public sealed class HumanSolver
{
    /// <summary>Every technique, easiest first.</summary>
    public static IReadOnlyList<ITechnique> AllTechniques { get; } = new ITechnique[]
    {
        new NakedSingle(),
        new HiddenSingle(),
        new NakedPair(),
        new PointingPair(),
    };

    private readonly IReadOnlyList<ITechnique> _techniques;

    public HumanSolver(IEnumerable<ITechnique>? techniques = null)
    {
        _techniques = (techniques ?? AllTechniques).ToList();
    }

    /// <summary>
    /// The simplest step available, or null if no technique sees one. The grid's pencil marks must
    /// already be filled in (see <see cref="Grid.FillCandidates"/>).
    /// </summary>
    public Step? NextStep(Grid grid) => NextStepAndTechnique(grid)?.Step;

    /// <summary>As <see cref="NextStep"/>, also saying which technique found the step (and so how hard it is).</summary>
    public (Step Step, ITechnique Technique)? NextStepAndTechnique(Grid grid)
    {
        foreach (ITechnique technique in _techniques)
        {
            Step? step = technique.FindStep(grid);
            if (step is not null)
                return (step, technique);
        }
        return null;
    }

    /// <summary>
    /// Carries out a step: writes in its digits and crosses out its marks. Returns every pencil
    /// mark that disappeared from an empty cell as a result, including those crossed out of a
    /// placed digit's peers, so a view can animate them.
    /// </summary>
    public static IReadOnlyList<Elimination> Apply(Grid grid, Step step)
    {
        var crossedOut = new List<Elimination>();

        foreach (Placement p in step.Placements)
        {
            foreach (int peer in Grid.Peers[p.Index])
                if (grid[peer] == 0 && grid.HasCandidate(peer, p.Digit))
                    crossedOut.Add(new Elimination(peer, p.Digit));
            grid.Place(p.Index, p.Digit);
        }

        foreach (Elimination e in step.Eliminations)
            if (grid.RemoveCandidate(e.Index, e.Digit))
                crossedOut.Add(e);

        return crossedOut;
    }

    /// <summary>Solves a copy of the puzzle step by step until it is full or no technique applies.</summary>
    public HumanSolveResult Solve(Grid puzzle)
    {
        Grid grid = puzzle.Clone();
        grid.FillCandidates();

        var steps = new List<Step>();
        var hardest = Difficulty.Easy;
        while (grid.FilledCount < Grid.CellCount && NextStepAndTechnique(grid) is { } found)
        {
            (Step step, ITechnique technique) = found;
            Apply(grid, step);
            steps.Add(step);
            if (technique.Difficulty > hardest)
                hardest = technique.Difficulty;
        }
        return new HumanSolveResult(grid, steps, hardest);
    }
}
