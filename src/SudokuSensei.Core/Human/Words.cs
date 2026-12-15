namespace SudokuSensei.Core.Human;

/// <summary>Small helpers for writing explanations.</summary>
internal static class Words
{
    /// <summary>"8", "4 and 8", "1, 3, 4 and 8".</summary>
    public static string List<T>(IReadOnlyList<T> items, string separator = ", ")
    {
        var text = items.Select(i => i?.ToString() ?? "").ToList();
        return text.Count switch
        {
            0 => "",
            1 => text[0],
            _ => string.Join(separator, text.Take(text.Count - 1)) + " and " + text[^1],
        };
    }

    public static string Capitalize(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>"a 7", but "an 8".</summary>
    public static string WithArticle(int digit) => digit == 8 ? "an 8" : $"a {digit}";

    /// <summary>
    /// Names a few cells as compactly as people do: "row 4, column 2", "row 4, columns 2 and 7",
    /// "rows 1 and 3, column 5", or each cell in full when they share neither.
    /// </summary>
    public static string Cells(IEnumerable<int> cells)
    {
        var list = cells.OrderBy(c => c).ToList();
        if (list.Count == 1)
            return Grid.NameOf(list[0]);

        var rows = list.Select(Grid.RowOf).Distinct().ToList();
        var columns = list.Select(Grid.ColumnOf).Distinct().ToList();
        if (rows.Count == 1)
            return $"row {rows[0] + 1}, columns {List(columns.Select(c => c + 1).ToList())}";
        if (columns.Count == 1)
            return $"rows {List(rows.Select(r => r + 1).ToList())}, column {columns[0] + 1}";
        return List(list.Select(Grid.NameOf).ToList(), "; ");
    }

    /// <summary>
    /// What a step crosses out, digit by digit: "3 from row 4, column 5, and 8 from row 4,
    /// columns 5 and 9". Digits crossed out of exactly the same cells are named together:
    /// "7 and 8 from row 2, columns 4 and 6".
    /// </summary>
    public static string CrossedOut(IEnumerable<Elimination> eliminations)
    {
        var parts = eliminations
            .GroupBy(e => e.Digit)
            .Select(g => (Digit: g.Key, Cells: Cells(g.Select(e => e.Index))))
            .GroupBy(x => x.Cells)
            .OrderBy(g => g.Min(x => x.Digit))
            .Select(g => $"{List(g.Select(x => x.Digit).OrderBy(d => d).ToList())} from {g.Key}")
            .ToList();
        return parts.Count switch
        {
            1 => parts[0],
            _ => string.Join(", ", parts.Take(parts.Count - 1)) + ", and " + parts[^1],
        };
    }
}
