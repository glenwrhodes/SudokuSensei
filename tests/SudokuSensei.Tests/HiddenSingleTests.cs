using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.Tests;

public class HiddenSingleTests
{
    private const string Classic =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    [Fact]
    public void Finds_a_digit_with_one_place_left_in_its_unit_and_explains_it()
    {
        var grid = Grid.Parse(Classic);
        grid.FillCandidates();
        Grid solution = BruteSolver.Solve(grid)!;

        Step? step = new HiddenSingle().FindStep(grid);

        Assert.NotNull(step);
        Placement p = Assert.Single(step.Placements);
        Unit unit = Assert.Single(step.Units);
        Assert.Equal(solution[p.Index], p.Digit);
        Assert.Contains(p.Index, unit.Cells);
        Assert.Equal(new[] { p.Index }, unit.Cells.Where(c => grid[c] == 0 && grid.HasCandidate(c, p.Digit)));
        string article = p.Digit == 8 ? "an" : "a";
        Assert.StartsWith($"{char.ToUpperInvariant(unit.ToString()[0])}{unit.ToString()[1..]} still needs {article} {p.Digit}, " +
                          $"and there is only one place left for it: {Grid.NameOf(p.Index)}.", step.Explanation);
        Assert.Contains("rule", step.Explanation);
    }

    [Fact]
    public void Solver_tries_naked_singles_before_hidden_singles()
    {
        var grid = Grid.Parse(Classic);
        grid.FillCandidates();

        Step? step = new HumanSolver().NextStep(grid);

        Assert.Equal("Naked single", step!.Technique);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Every_step_on_generated_puzzles_agrees_with_the_solution(int seed)
    {
        GeneratedPuzzle g = Generator.Generate(seed);

        HumanSolveResult result = new HumanSolver().Solve(g.Puzzle);

        foreach (Placement p in result.Steps.SelectMany(s => s.Placements))
            Assert.Equal(g.Solution[p.Index], p.Digit);
        for (int i = 0; i < Grid.CellCount; i++)
            if (result.Grid[i] == 0)
                Assert.True(result.Grid.HasCandidate(i, g.Solution[i]));
    }
}
