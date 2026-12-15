using SudokuSensei.Core;

namespace SudokuSensei.Tests;

public class GeneratorTests
{
    [Fact]
    public void Same_seed_gives_the_same_puzzle_and_different_seeds_differ()
    {
        Assert.Equal(Generator.Generate(42).Puzzle.ToString(), Generator.Generate(42).Puzzle.ToString());
        Assert.NotEqual(Generator.Generate(42).Puzzle.ToString(), Generator.Generate(43).Puzzle.ToString());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Puzzle_has_exactly_one_solution_matching_the_solved_grid(int seed)
    {
        GeneratedPuzzle g = Generator.Generate(seed);

        Assert.Equal(0, g.Solution.ToString().Count(ch => ch == '.'));
        Assert.Equal(1, BruteSolver.CountSolutions(g.Puzzle));
        Assert.Equal(g.Solution.ToString(), BruteSolver.Solve(g.Puzzle)!.ToString());
        for (int i = 0; i < Grid.CellCount; i++)
            Assert.True(g.Puzzle[i] == 0 || g.Puzzle[i] == g.Solution[i], $"clue at {i} disagrees with the solution");
    }

    [Fact]
    public void Clues_are_symmetric_and_every_remaining_pair_is_needed()
    {
        GeneratedPuzzle g = Generator.Generate(7);

        for (int i = 0; i <= 40; i++)
        {
            int mirror = 80 - i;
            Assert.Equal(g.Puzzle[i] == 0, g.Puzzle[mirror] == 0);
            if (g.Puzzle[i] == 0)
                continue;

            Grid fewer = g.Puzzle.Clone();
            fewer[i] = 0;
            fewer[mirror] = 0;
            Assert.Equal(2, BruteSolver.CountSolutions(fewer));
        }
    }

    [Fact]
    public void Steps_cover_every_pair_once_and_replay_to_the_puzzle()
    {
        var steps = new List<GeneratorStep>();
        GeneratedPuzzle g = Generator.Generate(5, steps.Add);

        Assert.Equal(41, steps.Count);
        Grid replay = g.Solution.Clone();
        foreach (GeneratorStep step in steps.Where(s => !s.Kept))
        {
            replay[step.First] = 0;
            replay[step.Second] = 0;
        }
        Assert.Equal(g.Puzzle.ToString(), replay.ToString());
    }
}
