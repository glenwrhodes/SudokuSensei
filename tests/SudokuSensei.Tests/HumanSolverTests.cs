using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.Tests;

public class HumanSolverTests
{
    private const string Classic =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    private const string ClassicSolution =
        "534678912672195348198342567859761423426853791713924856961537284287419635345286179";

    [Fact]
    public void FillCandidates_pencils_in_digits_not_in_the_row_column_or_box()
    {
        var grid = Grid.Parse(Classic);
        grid.FillCandidates();

        Assert.Equal(new[] { 1, 2, 4 }, grid.CandidatesOf(2));   // row 1, column 3
        Assert.Equal(new[] { 5 }, grid.CandidatesOf(40));        // row 5, column 5: the centre
        Assert.Empty(grid.CandidatesOf(0));                      // a given has no marks
    }

    [Fact]
    public void Place_crosses_the_digit_out_of_peers_only()
    {
        var grid = Grid.Parse(Classic);
        grid.FillCandidates();
        Assert.True(grid.HasCandidate(38, 5));                   // row 5, column 3: a peer
        Assert.True(grid.HasCandidate(56, 5));                   // row 7, column 3: not a peer

        grid.Place(40, 5);

        Assert.Equal(5, grid[40]);
        Assert.Empty(grid.CandidatesOf(40));
        Assert.All(Grid.Peers[40], p => Assert.False(grid.HasCandidate(p, 5)));
        Assert.True(grid.HasCandidate(56, 5));
    }

    [Fact]
    public void Naked_single_finds_a_cell_with_one_mark_and_explains_it()
    {
        var grid = Grid.Parse(Classic);
        grid.FillCandidates();

        Step? step = new NakedSingle().FindStep(grid);

        Assert.NotNull(step);
        Placement p = Assert.Single(step.Placements);
        Assert.Single(grid.CandidatesOf(p.Index));
        Assert.Equal(ClassicSolution[p.Index] - '0', p.Digit);
        Assert.Equal(new[] { p.Index }, step.Cells);
        Assert.StartsWith($"Only {p.Digit} fits in {Grid.NameOf(p.Index)}.", step.Explanation);
    }

    [Fact]
    public void Every_step_agrees_with_the_real_solution()
    {
        HumanSolveResult result = new HumanSolver().Solve(Grid.Parse(Classic));

        Assert.NotEmpty(result.Steps);
        foreach (Placement p in result.Steps.SelectMany(s => s.Placements))
            Assert.Equal(ClassicSolution[p.Index] - '0', p.Digit);

        // No cell may lose the mark for its real digit.
        for (int i = 0; i < Grid.CellCount; i++)
            if (result.Grid[i] == 0)
                Assert.True(result.Grid.HasCandidate(i, ClassicSolution[i] - '0'));
    }
}
