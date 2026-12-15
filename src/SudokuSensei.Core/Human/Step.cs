namespace SudokuSensei.Core.Human;

/// <summary>A digit written into a cell.</summary>
public readonly record struct Placement(int Index, int Digit);

/// <summary>A pencil mark crossed out of a cell.</summary>
public readonly record struct Elimination(int Index, int Digit);

public enum UnitKind
{
    Row,
    Column,
    Box,
}

/// <summary>A row, column or box, numbered from 0.</summary>
public readonly record struct Unit(UnitKind Kind, int Number)
{
    public IReadOnlyList<int> Cells => Kind switch
    {
        UnitKind.Row => Grid.Rows[Number],
        UnitKind.Column => Grid.Columns[Number],
        _ => Grid.Boxes[Number],
    };

    public static Unit RowOf(int index) => new(UnitKind.Row, Grid.RowOf(index));
    public static Unit ColumnOf(int index) => new(UnitKind.Column, Grid.ColumnOf(index));
    public static Unit BoxOf(int index) => new(UnitKind.Box, Grid.BoxOf(index));

    /// <summary>"row 5", "column 2", "box 9": 1-based, as people count, with a no-break space so they never wrap apart.</summary>
    public override string ToString() => $"{Kind.ToString().ToLowerInvariant()} {Number + 1}";
}

/// <summary>
/// One move a person could make, found by one technique: what it writes in, what it crosses
/// out, where to look, and why, in plain words.
/// </summary>
/// <param name="Technique">The technique's name, e.g. "Naked single".</param>
/// <param name="Placements">Digits it writes in. Placing a digit also crosses it out of the cell's peers.</param>
/// <param name="Eliminations">Pencil marks it crosses out on its own account.</param>
/// <param name="Cells">The cells the step is about: where the eye should go first.</param>
/// <param name="Units">The rows, columns and boxes the reasoning uses.</param>
/// <param name="Explanation">Why the step is true, the way a person would say it.</param>
public sealed record Step(
    string Technique,
    IReadOnlyList<Placement> Placements,
    IReadOnlyList<Elimination> Eliminations,
    IReadOnlyList<int> Cells,
    IReadOnlyList<Unit> Units,
    string Explanation);
