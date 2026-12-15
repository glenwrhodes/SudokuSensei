using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.Tests;

public class GradingTests
{
    private const string Classic =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    private static Difficulty? GradeOf(Grid puzzle) => new HumanSolver().Solve(puzzle).Grade;

    [Fact]
    public void Puzzles_are_graded_by_the_hardest_technique_they_need()
    {
        Assert.Equal(Difficulty.Easy, GradeOf(Grid.Parse(Classic)));            // singles only
        Assert.Equal(Difficulty.Medium, GradeOf(Generator.Generate(2).Puzzle));  // needs a naked pair
        Assert.Equal(Difficulty.Hard, GradeOf(Generator.Generate(7).Puzzle));    // needs a pointing pair
        Assert.Null(GradeOf(Generator.Generate(1).Puzzle));                      // the sensei gets stuck
    }

    [Fact]
    public void Generator_throws_away_puzzles_the_sensei_cannot_explain()
    {
        var candidates = new List<GradedCandidate>();
        GradedPuzzle graded = Generator.GenerateExplainable(1, candidates.Add);

        Assert.Null(candidates[0].Grade);                        // seed 1's own puzzle is rejected
        Assert.Equal(candidates.Count, graded.Attempts);
        Assert.True(graded.Attempts > 1);
        Assert.NotEqual(Generator.Generate(1).Puzzle.ToString(), graded.Generated.Puzzle.ToString());

        Assert.Equal(1, BruteSolver.CountSolutions(graded.Generated.Puzzle));
        Assert.Equal(graded.Difficulty, GradeOf(graded.Generated.Puzzle));
    }

    [Fact]
    public void An_explainable_seed_keeps_its_puzzle()
    {
        GradedPuzzle graded = Generator.GenerateExplainable(2);

        Assert.Equal(1, graded.Attempts);
        Assert.Equal(Generator.Generate(2).Puzzle.ToString(), graded.Generated.Puzzle.ToString());
        Assert.Equal(Difficulty.Medium, graded.Difficulty);
    }

    [Fact]
    public void Every_explainable_puzzle_really_solves_with_human_techniques()
    {
        for (int seed = 1; seed <= 40; seed++)
        {
            GradedPuzzle graded = Generator.GenerateExplainable(seed);
            HumanSolveResult solve = new HumanSolver().Solve(graded.Generated.Puzzle);
            Assert.True(solve.Solved, $"seed {seed}");
            Assert.Equal(graded.Generated.Solution.ToString(), solve.Grid.ToString());
        }
    }
}
