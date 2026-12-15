using System.Text;

namespace SudokuSensei.Core;

/// <summary>
/// A 9x9 Sudoku grid. Each cell holds 1-9, or 0 when empty.
/// Cells are numbered 0-80 row by row: index = row * 9 + column.
/// </summary>
public sealed class Grid
{
    public const int Size = 9;
    public const int CellCount = Size * Size;

    private readonly int[] _cells = new int[CellCount];

    public int this[int index]
    {
        get => _cells[index];
        set
        {
            if (value is < 0 or > 9)
                throw new ArgumentOutOfRangeException(nameof(value), value, "A cell holds 1-9, or 0 for empty.");
            _cells[index] = value;
        }
    }

    public int this[int row, int column]
    {
        get => this[IndexOf(row, column)];
        set => this[IndexOf(row, column)] = value;
    }

    public Grid Clone()
    {
        var copy = new Grid();
        Array.Copy(_cells, copy._cells, CellCount);
        return copy;
    }

    /// <summary>How many cells have a digit in them.</summary>
    public int FilledCount => _cells.Count(v => v != 0);

    public static int IndexOf(int row, int column)
    {
        if ((uint)row >= Size) throw new ArgumentOutOfRangeException(nameof(row));
        if ((uint)column >= Size) throw new ArgumentOutOfRangeException(nameof(column));
        return row * Size + column;
    }

    /// <summary>
    /// Reads the standard 81-character form: digits 1-9 for filled cells, '.' or '0' for empty
    /// ones, row by row. Whitespace is ignored, so a puzzle can be split across lines.
    /// </summary>
    public static Grid Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var grid = new Grid();
        int count = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (char.IsWhiteSpace(ch))
                continue;

            int value = ch switch
            {
                '.' or '0' => 0,
                >= '1' and <= '9' => ch - '0',
                _ => throw new FormatException($"Unexpected character '{ch}' at position {i}. Use 1-9, or '.' or '0' for an empty cell."),
            };

            if (count == CellCount)
                throw new FormatException($"Too many cells: a puzzle has exactly {CellCount}.");
            grid._cells[count++] = value;
        }

        if (count != CellCount)
            throw new FormatException($"Found {count} cells; a puzzle has exactly {CellCount}.");
        return grid;
    }

    /// <summary>The 81-character form, with '.' for empty cells.</summary>
    public override string ToString()
    {
        var sb = new StringBuilder(CellCount);
        foreach (int v in _cells)
            sb.Append(v == 0 ? '.' : (char)('0' + v));
        return sb.ToString();
    }
}
