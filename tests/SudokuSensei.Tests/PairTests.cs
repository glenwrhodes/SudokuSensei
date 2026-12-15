using System.Numerics;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.Tests;

public class PairTests
{
    private static readonly ITechnique[] SinglesOnly = { new NakedSingle(), new HiddenSingle() };

    /// <summary>The grid where singles run out on a generated puzzle.</summary>
    private static (Grid Stall, Grid Solution) StallOf(int seed)
    {
        GeneratedPuzzle g = Generator.Generate(seed);
        return (new HumanSolver(SinglesOnly).Solve(g.Puzzle).Grid, g.Solution);
    }

    [Fact]
    public void Naked_pair_crosses_its_two_digits_out_of_the_rest_of_the_unit()
    {
        (Grid stall, Grid solution) = StallOf(2);   // singles stall here; a naked pair is next

        Step? step = new NakedPair().FindStep(stall);

        Assert.NotNull(step);
        Assert.Empty(step.Placements);
        Assert.Equal(2, step.Cells.Count);
        int mask = stall.CandidateMask(step.Cells[0]);
        Assert.Equal(mask, stall.CandidateMask(step.Cells[1]));
        Assert.Equal(2, BitOperations.PopCount((uint)mask));

        Unit unit = Assert.Single(step.Units);
        Assert.NotEmpty(step.Eliminations);
        Assert.All(step.Eliminations, e =>
        {
            Assert.Contains(e.Index, unit.Cells);
            Assert.DoesNotContain(e.Index, step.Cells);
            Assert.True((mask & Grid.Bit(e.Digit)) != 0);
            Assert.NotEqual(solution[e.Index], e.Digit);
        });
        Assert.StartsWith($"In {unit}, two cells can only be", step.Explanation);
    }

    [Fact]
    public void Pointing_pair_crosses_the_digit_out_of_the_line_beyond_the_box()
    {
        GeneratedPuzzle g = Generator.Generate(7);   // its solve uses a pointing pair

        Step step = new HumanSolver().Solve(g.Puzzle).Steps.First(s => s.Technique.StartsWith("Pointing"));

        Unit box = step.Units[0], line = step.Units[1];
        Assert.Equal(UnitKind.Box, box.Kind);
        Assert.All(step.Cells, c => Assert.Contains(c, box.Cells));
        Assert.All(step.Cells, c => Assert.Contains(c, line.Cells));
        Assert.All(step.Eliminations, e =>
        {
            Assert.Contains(e.Index, line.Cells);
            Assert.DoesNotContain(e.Index, box.Cells);
            Assert.NotEqual(g.Solution[e.Index], e.Digit);
        });
    }

    [Fact]
    public void No_step_ever_crosses_out_a_cells_real_digit()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            GeneratedPuzzle g = Generator.Generate(seed);
            foreach (Step step in new HumanSolver().Solve(g.Puzzle).Steps)
            {
                Assert.All(step.Placements, p => Assert.Equal(g.Solution[p.Index], p.Digit));
                Assert.All(step.Eliminations, e => Assert.NotEqual(g.Solution[e.Index], e.Digit));
            }
        }
    }
}
