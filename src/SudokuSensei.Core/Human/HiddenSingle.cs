namespace SudokuSensei.Core.Human;

/// <summary>
/// A digit with only one place left in a row, column or box. The cell may still have other
/// pencil marks (that is what hides it), but the unit needs the digit somewhere, and every other
/// empty cell in the unit is ruled out, so it must go there.
/// </summary>
public sealed class HiddenSingle : ITechnique
{
    public string Name => "Hidden single";

    public Difficulty Difficulty => Difficulty.Easy;

    /// <summary>People scan boxes first, then rows, then columns.</summary>
    private static readonly IReadOnlyList<Unit> SearchOrder =
        Enumerable.Range(0, 9).Select(n => new Unit(UnitKind.Box, n))
            .Concat(Enumerable.Range(0, 9).Select(n => new Unit(UnitKind.Row, n)))
            .Concat(Enumerable.Range(0, 9).Select(n => new Unit(UnitKind.Column, n)))
            .ToArray();

    public Step? FindStep(Grid grid)
    {
        foreach (Unit unit in SearchOrder)
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                if (unit.Cells.Any(c => grid[c] == digit))
                    continue; // already placed in this unit

                int spot = -1, places = 0;
                foreach (int c in unit.Cells)
                {
                    if (grid[c] == 0 && grid.HasCandidate(c, digit))
                    {
                        places++;
                        spot = c;
                    }
                }

                if (places == 1)
                {
                    return new Step(
                        Name,
                        new[] { new Placement(spot, digit) },
                        Array.Empty<Elimination>(),
                        new[] { spot },
                        new[] { unit },
                        Explain(grid, unit, digit, spot));
                }
            }
        }
        return null;
    }

    /// <summary>
    /// "Box 2 still needs a 6, and there is only one place left for it: row 1, column 6. The 6s
    /// in rows 2 and 3, and in columns 4 and 5, rule out every other empty cell in the box."
    /// </summary>
    private static string Explain(Grid grid, Unit unit, int digit, int spot)
    {
        string kind = unit.Kind.ToString().ToLowerInvariant();
        string opening = $"{Words.Capitalize(unit.ToString())} still needs {Words.WithArticle(digit)}, and there is only one place left for it: {Grid.NameOf(spot)}.";

        var others = unit.Cells.Where(c => c != spot && grid[c] == 0).ToHashSet();
        if (others.Count == 0)
            return $"{opening} It is the {kind}'s only empty cell.";

        // Which placed digits rule out the other cells? Pick a small set greedily, naming each by
        // the line it acts along: "the 7 in row 4".
        var sources = Enumerable.Range(0, Grid.CellCount).Where(c => grid[c] == digit).ToList();
        var blockers = new List<Unit>();
        var uncovered = new HashSet<int>(others);
        while (uncovered.Count > 0)
        {
            int best = -1;
            List<int> bestCovers = new();
            foreach (int s in sources)
            {
                var covers = uncovered.Where(c => Grid.Peers[s].Contains(c)).ToList();
                if (covers.Count > bestCovers.Count)
                {
                    best = s;
                    bestCovers = covers;
                }
            }
            if (best < 0)
                break;

            blockers.Add(LineThrough(best, bestCovers, unit.Kind));
            uncovered.ExceptWith(bestCovers);
            sources.Remove(best);
        }

        var sentences = new List<string> { opening };
        if (blockers.Count > 0)
        {
            string who = blockers.Count == 1 ? $"The {digit} in {blockers[0]}" : $"The {digit}s in {DescribeLines(blockers)}";
            string what = uncovered.Count == 0 ? $"every other empty cell in the {kind}" : $"the other empty cells in the {kind}";
            sentences.Add($"{who} {(blockers.Count == 1 ? "rules" : "rule")} out {what}.");
        }
        if (uncovered.Count > 0)
            sentences.Add(blockers.Count == 0
                ? $"Every other empty cell in the {kind} had its {digit} crossed out earlier."
                : $"The rest had their {digit} crossed out earlier.");

        return string.Join(" ", sentences);
    }

    /// <summary>
    /// Names several lines, grouped by kind: "row 2 and column 4", "rows 2 and 3",
    /// "rows 2 and 3, and in columns 4 and 5".
    /// </summary>
    private static string DescribeLines(IEnumerable<Unit> lines)
    {
        var groups = lines
            .GroupBy(u => u.Kind)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var numbers = g.Select(u => u.Number + 1).OrderBy(n => n).ToList();
                string kind = g.Key.ToString().ToLowerInvariant();
                return (Plural: numbers.Count > 1, Text: numbers.Count == 1 ? $"{kind} {numbers[0]}" : $"{kind}s {Words.List(numbers)}");
            })
            .ToList();

        // Plain list when every group is a single line; otherwise separate the groups clearly.
        if (groups.All(g => !g.Plural))
            return Words.List(groups.Select(g => g.Text).ToList());
        return string.Join(", and in ", groups.Select(g => g.Text)) + (groups.Count > 1 ? "," : "");
    }

    /// <summary>
    /// The row, column or box through which a placed digit sees the cells it rules out. It lies
    /// outside the unit being explained, so it reaches in along a line of a different kind.
    /// </summary>
    private static Unit LineThrough(int source, IReadOnlyList<int> covered, UnitKind explaining)
    {
        int first = covered[0];
        bool sameRow = covered.All(c => Grid.RowOf(c) == Grid.RowOf(source));
        bool sameColumn = covered.All(c => Grid.ColumnOf(c) == Grid.ColumnOf(source));
        bool sameBox = covered.All(c => Grid.BoxOf(c) == Grid.BoxOf(source));

        // Prefer the line that crosses the unit: for a row unit, a column or box; and so on.
        if (sameBox && explaining != UnitKind.Box) return Unit.BoxOf(source);
        if (sameRow && explaining != UnitKind.Row) return Unit.RowOf(source);
        if (sameColumn && explaining != UnitKind.Column) return Unit.ColumnOf(source);
        return Unit.BoxOf(first); // not reached when the source is a peer of every covered cell
    }
}
