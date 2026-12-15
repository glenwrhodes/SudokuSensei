using SudokuSensei.Core;

namespace SudokuSensei.Tests;

public class BruteSolverTests
{
    private const string Classic =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    private const string ClassicSolution =
        "534678912672195348198342567859761423426853791713924856961537284287419635345286179";

    [Fact]
    public void Solve_finds_the_known_solution_to_the_classic_puzzle()
    {
        Grid? solution = BruteSolver.Solve(Grid.Parse(Classic));

        Assert.NotNull(solution);
        Assert.Equal(ClassicSolution, solution.ToString());
    }

    [Fact]
    public void CountSolutions_says_unique_none_or_many_and_stops_at_two()
    {
        string clash = "55" + Classic[2..];        // two 5s in the top row
        string empty = new('.', 81);                // billions of solutions; must stop at 2

        Assert.Equal(1, BruteSolver.CountSolutions(Grid.Parse(Classic)));
        Assert.Equal(0, BruteSolver.CountSolutions(Grid.Parse(clash)));
        Assert.Equal(2, BruteSolver.CountSolutions(Grid.Parse(empty)));
        Assert.Equal(1, BruteSolver.CountSolutions(Grid.Parse(ClassicSolution)));
    }

    [Fact]
    public void Replaying_the_steps_backtracks_and_ends_on_the_solution()
    {
        var steps = new List<SolverStep>();
        BruteSolver.Solve(Grid.Parse(Classic), steps.Add);

        var replay = Grid.Parse(Classic);
        foreach (SolverStep step in steps)
            replay[step.Index] = step.Digit;

        Assert.Contains(steps, s => s.IsRemoval);
        Assert.Equal(ClassicSolution, replay.ToString());
    }
}
