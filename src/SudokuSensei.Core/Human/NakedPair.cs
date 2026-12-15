namespace SudokuSensei.Core.Human;

/// <summary>
/// Two cells in a row, column or box whose pencil marks are the same two digits. Between them
/// they must take both digits, one each, so no other cell in that unit can have either. It places
/// nothing, but the marks it crosses out are often what turns up the next single.
/// </summary>
public sealed class NakedPair : ITechnique
{
    public string Name => "Naked pair";

    public Difficulty Difficulty => Difficulty.Medium;

    /// <summary>Rows and columns first, then boxes: pairs in a line are easier to spot.</summary>
    private static readonly IReadOnlyList<Unit> SearchOrder =
        Enumerable.Range(0, 9).Select(n => new Unit(UnitKind.Row, n))
            .Concat(Enumerable.Range(0, 9).Select(n => new Unit(UnitKind.Column, n)))
            .Concat(Enumerable.Range(0, 9).Select(n => new Unit(UnitKind.Box, n)))
            .ToArray();

    public Step? FindStep(Grid grid)
    {
        foreach (Unit unit in SearchOrder)
        {
            var twoMarkCells = unit.Cells
                .Where(c => grid[c] == 0 && BitCount(grid.CandidateMask(c)) == 2)
                .ToList();

            for (int a = 0; a < twoMarkCells.Count; a++)
            {
                for (int b = a + 1; b < twoMarkCells.Count; b++)
                {
                    int first = twoMarkCells[a], second = twoMarkCells[b];
                    int mask = grid.CandidateMask(first);
                    if (grid.CandidateMask(second) != mask)
                        continue;

                    var eliminations = new List<Elimination>();
                    foreach (int c in unit.Cells)
                    {
                        if (c == first || c == second || grid[c] != 0)
                            continue;
                        foreach (int d in Grid.Digits(mask))
                            if (grid.HasCandidate(c, d))
                                eliminations.Add(new Elimination(c, d));
                    }

                    // A pair that crosses nothing out is true but not a step.
                    if (eliminations.Count == 0)
                        continue;

                    return new Step(
                        Name,
                        Array.Empty<Placement>(),
                        eliminations,
                        new[] { first, second },
                        new[] { unit },
                        Explain(unit, first, second, mask, eliminations));
                }
            }
        }
        return null;
    }

    /// <summary>
    /// "In row 4, two cells can only be 3 or 8: row 4, columns 2 and 7. One of them must be the 3
    /// and the other the 8, so no other cell in the row can be either. Cross out 3 from row 4,
    /// column 5, and 8 from row 4, columns 5 and 9."
    /// </summary>
    private static string Explain(Unit unit, int first, int second, int mask, IReadOnlyList<Elimination> eliminations)
    {
        int[] digits = Grid.Digits(mask).ToArray();
        string kind = unit.Kind.ToString().ToLowerInvariant();
        return $"In {unit}, two cells can only be {digits[0]} or {digits[1]}: {Words.Cells(new[] { first, second })}. " +
               $"One of them must be the {digits[0]} and the other the {digits[1]}, so no other cell in the {kind} can be either. " +
               $"Cross out {Words.CrossedOut(eliminations)}.";
    }

    private static int BitCount(int mask) => System.Numerics.BitOperations.PopCount((uint)mask);
}
