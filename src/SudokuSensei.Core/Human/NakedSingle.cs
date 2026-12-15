namespace SudokuSensei.Core.Human;

/// <summary>
/// The simplest move: a cell with only one pencil mark left. Every other digit is already in its
/// row, column or box (or was crossed out earlier), so that last digit must go there.
/// </summary>
public sealed class NakedSingle : ITechnique
{
    public string Name => "Naked single";

    public Difficulty Difficulty => Difficulty.Easy;

    public Step? FindStep(Grid grid)
    {
        for (int i = 0; i < Grid.CellCount; i++)
        {
            int mask = grid.CandidateMask(i);
            if (grid[i] != 0 || mask == 0 || (mask & (mask - 1)) != 0)
                continue; // filled, or not exactly one candidate

            int digit = Grid.Digits(mask).Single();
            return new Step(
                Name,
                new[] { new Placement(i, digit) },
                Array.Empty<Elimination>(),
                new[] { i },
                new[] { Unit.RowOf(i), Unit.ColumnOf(i), Unit.BoxOf(i) },
                Explain(grid, i, digit));
        }
        return null;
    }

    /// <summary>
    /// "Only 5 fits in row 5, column 5. Its row already has 1, 3, 4 and 8. Its column adds
    /// 2, 6, 7 and 9. That leaves just 5."
    /// </summary>
    private static string Explain(Grid grid, int index, int digit)
    {
        var seen = new HashSet<int>();
        IReadOnlyList<int> Adds(IEnumerable<int> cells)
        {
            var found = cells.Select(c => grid[c]).Where(v => v != 0 && seen.Add(v)).OrderBy(v => v).ToList();
            return found;
        }

        IReadOnlyList<int> row = Adds(Grid.Rows[Grid.RowOf(index)]);
        IReadOnlyList<int> column = Adds(Grid.Columns[Grid.ColumnOf(index)]);
        IReadOnlyList<int> box = Adds(Grid.Boxes[Grid.BoxOf(index)]);
        var earlier = Enumerable.Range(1, 9).Where(d => d != digit && !seen.Contains(d)).ToList();

        var clauses = new List<string>();
        if (row.Count > 0) clauses.Add($"its row already has {Words.List(row)}");
        if (column.Count > 0) clauses.Add(clauses.Count == 0 ? $"its column already has {Words.List(column)}" : $"its column adds {Words.List(column)}");
        if (box.Count > 0) clauses.Add(clauses.Count == 0 ? $"its box already has {Words.List(box)}" : $"its box adds {Words.List(box)}");
        if (earlier.Count > 0) clauses.Add($"{Words.List(earlier)} {(earlier.Count == 1 ? "was" : "were")} crossed out earlier");

        // One short sentence per clause: lists of digits inside one long sentence get muddled.
        string reasons = string.Join(" ", clauses.Select(c => Words.Capitalize(c) + "."));
        // A no-break space keeps the final digit from being stranded alone on the last line.
        return $"Only {digit} fits in {Grid.NameOf(index)}. {reasons} That leaves just {digit}.";
    }
}
