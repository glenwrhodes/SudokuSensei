namespace SudokuSensei.Core.Human;

/// <summary>
/// Inside a box, every place left for a digit lies in one row (or one column). The box's copy of
/// that digit must land there, so that row's copy is the same one, and no cell of the row
/// outside the box can hold it. The marks "point" along the line out of the box. Covers pairs
/// and triples alike.
/// </summary>
public sealed class PointingPair : ITechnique
{
    public string Name => "Pointing pair";

    public Difficulty Difficulty => Difficulty.Hard;

    public Step? FindStep(Grid grid)
    {
        for (int box = 0; box < 9; box++)
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                var spots = Grid.Boxes[box].Where(c => grid[c] == 0 && grid.HasCandidate(c, digit)).ToList();
                if (spots.Count < 2)
                    continue; // none, or a hidden single

                foreach (Unit line in LinesThrough(spots))
                {
                    var eliminations = line.Cells
                        .Where(c => Grid.BoxOf(c) != box && grid[c] == 0 && grid.HasCandidate(c, digit))
                        .Select(c => new Elimination(c, digit))
                        .ToList();
                    if (eliminations.Count == 0)
                        continue;

                    var boxUnit = new Unit(UnitKind.Box, box);
                    return new Step(
                        spots.Count == 2 ? Name : "Pointing triple",
                        Array.Empty<Placement>(),
                        eliminations,
                        spots,
                        new[] { boxUnit, line },
                        Explain(boxUnit, line, digit, spots, eliminations));
                }
            }
        }
        return null;
    }

    /// <summary>The row and/or column that all the spots share (at most one of each).</summary>
    private static IEnumerable<Unit> LinesThrough(IReadOnlyList<int> spots)
    {
        if (spots.All(c => Grid.RowOf(c) == Grid.RowOf(spots[0])))
            yield return Unit.RowOf(spots[0]);
        if (spots.All(c => Grid.ColumnOf(c) == Grid.ColumnOf(spots[0])))
            yield return Unit.ColumnOf(spots[0]);
    }

    /// <summary>
    /// "In box 4, the 6 can only go in row 5: row 5, columns 1 and 3. Whichever cell it is, it is
    /// also the 6 for row 5, so no other cell in row 5 can be 6. Cross out 6 from row 5, columns 7 and 8."
    /// </summary>
    private static string Explain(Unit box, Unit line, int digit, IReadOnlyList<int> spots, IReadOnlyList<Elimination> eliminations)
    {
        return $"In {box}, the {digit} can only go in {line}: {Words.Cells(spots)}. " +
               $"Whichever cell it is, it is also the {digit} for {line}, so no other cell in {line} can be {digit}. " +
               $"Cross out {Words.CrossedOut(eliminations)}.";
    }
}
