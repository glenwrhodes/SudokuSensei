namespace SudokuSensei.Core.Human;

/// <summary>How hard a puzzle is, by the hardest technique a person needs to solve it.</summary>
public enum Difficulty
{
    /// <summary>Singles only: naked and hidden singles.</summary>
    Easy,

    /// <summary>Needs a naked pair somewhere.</summary>
    Medium,

    /// <summary>Needs a pointing pair somewhere.</summary>
    Hard,
}

/// <summary>One way a person reasons about a Sudoku.</summary>
public interface ITechnique
{
    string Name { get; }

    /// <summary>A puzzle that needs this technique is at least this hard.</summary>
    Difficulty Difficulty { get; }

    /// <summary>
    /// Looks at the grid and its pencil marks and returns one step this technique can make, or
    /// null if it sees nothing. It must not change the grid.
    /// </summary>
    Step? FindStep(Grid grid);
}
