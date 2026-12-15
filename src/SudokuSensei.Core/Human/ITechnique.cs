namespace SudokuSensei.Core.Human;

/// <summary>One way a person reasons about a Sudoku.</summary>
public interface ITechnique
{
    string Name { get; }

    /// <summary>
    /// Looks at the grid and its pencil marks and returns one step this technique can make, or
    /// null if it sees nothing. It must not change the grid.
    /// </summary>
    Step? FindStep(Grid grid);
}
