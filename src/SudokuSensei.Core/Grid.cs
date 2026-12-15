using System.Text;

namespace SudokuSensei.Core;

/// <summary>
/// A 9x9 Sudoku grid. Each cell holds 1-9, or 0 when empty, plus its pencil marks: the digits
/// still possible there, as a 9-bit mask (bit d-1 for digit d).
/// Cells are numbered 0-80 row by row: index = row * 9 + column.
/// </summary>
public sealed class Grid
{
    public const int Size = 9;
    public const int CellCount = Size * Size;
    public const int AllDigits = 0x1FF;

    private readonly int[] _cells = new int[CellCount];
    private readonly int[] _candidates = new int[CellCount];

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
        Array.Copy(_candidates, copy._candidates, CellCount);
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

    // ---- Pencil marks -------------------------------------------------------------------

    /// <summary>The digits still possible in a cell, as a mask (bit d-1 for digit d). 0 for a filled cell.</summary>
    public int CandidateMask(int index) => _candidates[index];

    public bool HasCandidate(int index, int digit) => (_candidates[index] & Bit(digit)) != 0;

    /// <summary>The digits still possible in a cell, smallest first.</summary>
    public IEnumerable<int> CandidatesOf(int index) => Digits(_candidates[index]);

    /// <summary>Crosses a digit out of a cell's pencil marks. Returns false if it was not there.</summary>
    public bool RemoveCandidate(int index, int digit)
    {
        int bit = Bit(digit);
        if ((_candidates[index] & bit) == 0)
            return false;
        _candidates[index] &= ~bit;
        return true;
    }

    /// <summary>
    /// Pencils in every empty cell from scratch: each digit not already used in the cell's row,
    /// column or box. Filled cells get no marks.
    /// </summary>
    public void FillCandidates()
    {
        for (int i = 0; i < CellCount; i++)
        {
            if (_cells[i] != 0)
            {
                _candidates[i] = 0;
                continue;
            }

            int used = 0;
            foreach (int peer in Peers[i])
                if (_cells[peer] != 0)
                    used |= Bit(_cells[peer]);
            _candidates[i] = AllDigits & ~used;
        }
    }

    /// <summary>
    /// Writes a digit into a cell the way a solver does: the cell loses its pencil marks, and the
    /// digit is crossed out of every cell that shares its row, column or box.
    /// </summary>
    public void Place(int index, int digit)
    {
        this[index] = digit;
        _candidates[index] = 0;
        foreach (int peer in Peers[index])
            _candidates[peer] &= ~Bit(digit);
    }

    public static int Bit(int digit) => 1 << (digit - 1);

    /// <summary>The digits in a mask, smallest first.</summary>
    public static IEnumerable<int> Digits(int mask)
    {
        for (int d = 1; d <= 9; d++)
            if ((mask & Bit(d)) != 0)
                yield return d;
    }

    // ---- Rows, columns, boxes and peers ---------------------------------------------------

    public static int RowOf(int index) => index / Size;
    public static int ColumnOf(int index) => index % Size;
    public static int BoxOf(int index) => index / 27 * 3 + index % 9 / 3;

    /// <summary>The cells of each row, top to bottom.</summary>
    public static readonly IReadOnlyList<int[]> Rows =
        Enumerable.Range(0, Size).Select(r => Enumerable.Range(0, Size).Select(c => r * Size + c).ToArray()).ToArray();

    /// <summary>The cells of each column, left to right.</summary>
    public static readonly IReadOnlyList<int[]> Columns =
        Enumerable.Range(0, Size).Select(c => Enumerable.Range(0, Size).Select(r => r * Size + c).ToArray()).ToArray();

    /// <summary>The cells of each 3x3 box, in reading order (box 0 top-left, box 8 bottom-right).</summary>
    public static readonly IReadOnlyList<int[]> Boxes =
        Enumerable.Range(0, Size).Select(b => Enumerable.Range(0, CellCount).Where(i => BoxOf(i) == b).ToArray()).ToArray();

    /// <summary>For each cell, the 20 other cells that share its row, column or box.</summary>
    public static readonly IReadOnlyList<int[]> Peers =
        Enumerable.Range(0, CellCount)
            .Select(i => Enumerable.Range(0, CellCount)
                .Where(j => j != i && (RowOf(j) == RowOf(i) || ColumnOf(j) == ColumnOf(i) || BoxOf(j) == BoxOf(i)))
                .ToArray())
            .ToArray();

    /// <summary>
    /// "row 5, column 3": how explanations name a cell (1-based, as people count). No-break spaces
    /// keep "row" and "5" together when the text wraps.
    /// </summary>
    public static string NameOf(int index) => $"row {RowOf(index) + 1}, column {ColumnOf(index) + 1}";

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
