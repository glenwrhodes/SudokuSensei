using SudokuSensei.Core;
using SudokuSensei.Core.Game;
using SudokuSensei.Core.Human;

namespace SudokuSensei.Tests;

public class GameSessionTests
{
    private const string Classic =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    private static GameSession NewClassic()
    {
        var puzzle = Grid.Parse(Classic);
        return new GameSession(puzzle, BruteSolver.Solve(puzzle)!, Difficulty.Easy);
    }

    /// <summary>An empty cell and a digit that is wrong there but clashes with nothing on the board.</summary>
    private static (int Cell, int Digit) QuietMistake(GameSession game)
    {
        Grid board = game.Board();
        for (int i = 0; i < Grid.CellCount; i++)
            if (board[i] == 0)
                foreach (int d in board.CandidatesOf(i))
                    if (d != game.Solution[i])
                        return (i, d);
        throw new InvalidOperationException("no quiet mistake available");
    }

    [Fact]
    public void Typing_fills_empty_cells_but_never_givens()
    {
        GameSession game = NewClassic();

        Assert.False(game.Enter(0, 9));               // row 1, column 1 is a given 5
        Assert.True(game.Enter(2, 4));                // row 1, column 3 is empty; 4 is right
        Assert.Equal(4, game.ValueAt(2));
        Assert.False(game.IsWrong(2));
        Assert.True(game.Enter(2, 0));                // erase
        Assert.Equal(0, game.ValueAt(2));
    }

    [Fact]
    public void A_clashing_digit_shows_red_at_once_a_quiet_one_only_when_caught()
    {
        GameSession game = NewClassic();
        game.Enter(2, 5);                             // a second 5 in row 1
        Assert.True(game.Clashes(2));
        Assert.True(game.ShowsAsWrong(2));

        game.Enter(2, 0);
        (int cell, int digit) = QuietMistake(game);
        game.Enter(cell, digit);
        Assert.True(game.IsWrong(cell));
        Assert.False(game.ShowsAsWrong(cell));        // nothing visibly wrong yet

        game.PressHint();
        Assert.True(game.ShowsAsWrong(cell));         // the sensei pointed it out
    }

    [Fact]
    public void Hint_points_out_a_mistake_first_and_erases_it_on_the_second_press()
    {
        GameSession game = NewClassic();
        game.Enter(2, 4);                             // right
        (int cell, int digit) = QuietMistake(game);
        game.Enter(cell, digit);                      // wrong

        (Hint first, bool applied) = game.PressHint();
        Assert.False(applied);
        Assert.Equal(HintKind.Mistake, first.Kind);
        Assert.Equal(cell, first.Cell);
        Assert.StartsWith($"The {digit} in {Grid.NameOf(cell)} is not right.", first.Explanation);

        (Hint second, applied) = game.PressHint();
        Assert.True(applied);
        Assert.Same(first, second);
        Assert.Equal(0, game.ValueAt(cell));
        Assert.Equal(4, game.ValueAt(2));             // the right digit is untouched
    }

    [Fact]
    public void Hint_shows_a_step_then_carries_it_out_and_typing_cancels_a_waiting_hint()
    {
        GameSession game = NewClassic();

        (Hint shown, _) = game.PressHint();
        Assert.Equal(HintKind.Step, shown.Kind);
        Placement p = shown.Step!.Placements[0];
        Assert.Equal(0, game.ValueAt(p.Index));       // not filled in until the second press

        game.PressHint();
        Assert.Equal(p.Digit, game.ValueAt(p.Index));

        game.PressHint();
        Assert.NotNull(game.Pending);
        game.Enter(2, 4);
        Assert.Null(game.Pending);
    }

    [Fact]
    public void Pressing_hint_alone_solves_a_hard_puzzle_through_its_pointing_pair()
    {
        GameSession game = GameSession.From(Generator.GenerateExplainable(3, Difficulty.Hard));
        var techniques = new HashSet<string>();

        for (int presses = 0; presses < 400 && !game.IsSolved; presses++)
        {
            (Hint hint, bool applied) = game.PressHint();
            Assert.NotEqual(HintKind.NoStep, hint.Kind);
            if (!applied && hint.Step is not null)
                techniques.Add(hint.Step.Technique);
        }

        Assert.True(game.IsSolved);
        Assert.Contains(techniques, t => t.StartsWith("Pointing"));
        Assert.Equal(HintKind.Solved, game.PressHint().Hint.Kind);
    }

    [Fact]
    public void New_puzzles_come_in_the_grade_asked_for()
    {
        foreach (Difficulty wanted in Enum.GetValues<Difficulty>())
        {
            GradedPuzzle graded = Generator.GenerateExplainable(11, wanted);
            Assert.Equal(wanted, graded.Difficulty);
            Assert.Equal(wanted, new HumanSolver().Solve(graded.Generated.Puzzle).Grade);
        }
    }
}
