using SudokuSensei.Core.Human;

namespace SudokuSensei.Core.Game;

public enum HintKind
{
    /// <summary>One of the player's digits is wrong; pressing Hint again erases it.</summary>
    Mistake,

    /// <summary>The next step a person would take; pressing Hint again carries it out.</summary>
    Step,

    /// <summary>The puzzle is finished.</summary>
    Solved,

    /// <summary>No technique applies. Graded puzzles never get here, but a hand-entered one could.</summary>
    NoStep,
}

/// <summary>What the sensei says when Hint is pressed.</summary>
/// <param name="Cell">For a mistake, the cell holding the wrong digit.</param>
public sealed record Hint(HintKind Kind, string Title, string Explanation, Step? Step = null, int? Cell = null);

/// <summary>
/// One puzzle being played: the givens, the player's digits, and the sensei's pencil marks, plus
/// the hint state. Hint works in two presses: the first shows a hint, the second carries it out.
/// A wrong digit is always pointed out before any step, because every step after it would be
/// built on the mistake.
/// </summary>
public sealed class GameSession
{
    private readonly Grid _entries = new();
    private readonly List<Elimination> _crossedOut = new();
    private readonly HashSet<int> _caught = new();
    private readonly HumanSolver _solver = new();

    public GameSession(Grid puzzle, Grid solution, Difficulty difficulty)
    {
        Puzzle = puzzle.Clone();
        Solution = solution.Clone();
        Difficulty = difficulty;
    }

    public static GameSession From(GradedPuzzle graded) =>
        new(graded.Generated.Puzzle, graded.Generated.Solution, graded.Difficulty);

    public Grid Puzzle { get; }
    public Grid Solution { get; }
    public Difficulty Difficulty { get; }

    /// <summary>The hint shown and waiting for a second press, if any.</summary>
    public Hint? Pending { get; private set; }

    public bool IsGiven(int index) => Puzzle[index] != 0;

    /// <summary>The player's digit in a cell (including digits a hint filled in), or 0.</summary>
    public int EntryAt(int index) => _entries[index];

    /// <summary>The digit showing in a cell, given or entered, or 0.</summary>
    public int ValueAt(int index) => IsGiven(index) ? Puzzle[index] : _entries[index];

    /// <summary>The player's digits as a grid (givens' cells are 0), for drawing.</summary>
    public Grid Entries => _entries.Clone();

    public bool IsWrong(int index) => _entries[index] != 0 && _entries[index] != Solution[index];

    /// <summary>True when the cell's entered digit also appears in its row, column or box.</summary>
    public bool Clashes(int index) => ClashingPeer(index) is not null;

    /// <summary>
    /// Should this digit be inked red? A digit that clashes with another breaks the rules for all
    /// to see; a wrong digit that does not clash stays quiet until the sensei points it out.
    /// </summary>
    public bool ShowsAsWrong(int index) => _entries[index] != 0 && (Clashes(index) || _caught.Contains(index));

    public bool IsSolved => Enumerable.Range(0, Grid.CellCount).All(i => ValueAt(i) == Solution[i]);

    /// <summary>Writes a digit into an empty cell, or erases it with 0. Givens cannot be changed.</summary>
    public bool Enter(int index, int digit)
    {
        if (IsGiven(index) || digit is < 0 or > 9)
            return false;
        if (_entries[index] == digit)
            return true;

        _entries[index] = digit;
        _caught.Remove(index);
        Pending = null; // the board changed, so whatever was about to be shown may no longer hold
        return true;
    }

    /// <summary>
    /// The board as the sensei sees it: every digit showing, and the pencil marks those digits
    /// leave, less any the sensei's hints have crossed out.
    /// </summary>
    public Grid Board()
    {
        Grid board = Puzzle.Clone();
        for (int i = 0; i < Grid.CellCount; i++)
            if (_entries[i] != 0 && !IsGiven(i))
                board[i] = _entries[i];
        board.FillCandidates();
        foreach (Elimination e in _crossedOut)
            if (board[e.Index] == 0)
                board.RemoveCandidate(e.Index, e.Digit);
        return board;
    }

    /// <summary>
    /// Press Hint. With a hint waiting, carries it out and returns it with Applied set; otherwise
    /// works out what to say and leaves it waiting for the next press.
    /// </summary>
    public (Hint Hint, bool Applied) PressHint()
    {
        if (Pending is { } waiting)
        {
            Carry(waiting);
            Pending = null;
            return (waiting, true);
        }

        Hint hint = NextHint();
        if (hint.Kind is HintKind.Mistake or HintKind.Step)
            Pending = hint;
        return (hint, false);
    }

    private Hint NextHint()
    {
        if (IsSolved)
            return new Hint(HintKind.Solved, "Solved", "Every cell is filled and every digit is right. Well done.");

        // Mistakes first: any step after a wrong digit would rest on it.
        int wrong = Enumerable.Range(0, Grid.CellCount).FirstOrDefault(IsWrong, -1);
        if (wrong >= 0)
        {
            _caught.Add(wrong);
            return new Hint(HintKind.Mistake, "A mistake", ExplainMistake(wrong), Cell: wrong);
        }

        Step? step = _solver.NextStep(Board());
        return step is null
            ? new Hint(HintKind.NoStep, "No next step", "None of the sensei's techniques can move from here.")
            : new Hint(HintKind.Step, step.Technique, step.Explanation, step);
    }

    private void Carry(Hint hint)
    {
        switch (hint.Kind)
        {
            case HintKind.Mistake:
                _entries[hint.Cell!.Value] = 0;
                _caught.Remove(hint.Cell.Value);
                break;
            case HintKind.Step:
                foreach (Placement p in hint.Step!.Placements)
                    _entries[p.Index] = p.Digit;
                _crossedOut.AddRange(hint.Step.Eliminations);
                break;
        }
    }

    private string ExplainMistake(int index)
    {
        int digit = _entries[index];
        string where = $"The {digit} in {Grid.NameOf(index)}";

        if (ClashingPeer(index) is { } other)
        {
            string unit = Grid.RowOf(other) == Grid.RowOf(index) ? "row"
                : Grid.ColumnOf(other) == Grid.ColumnOf(index) ? "column" : "box";
            return $"{where} clashes with the {digit} in {Grid.NameOf(other)}, in the same {unit}. " +
                   "Each row, column and box holds each digit only once.";
        }

        return $"{where} is not right. Nothing clashes with it yet, but this cell needs a different digit, " +
               "and every step from here would be built on the mistake.";
    }

    private int? ClashingPeer(int index)
    {
        int digit = _entries[index];
        if (digit == 0 || IsGiven(index))
            return null;
        foreach (int peer in Grid.Peers[index])
            if (ValueAt(peer) == digit)
                return peer;
        return null;
    }
}
