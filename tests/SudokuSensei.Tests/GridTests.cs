using SudokuSensei.Core;

namespace SudokuSensei.Tests;

public class GridTests
{
    private const string Classic =
        "53..7....6..195....98....6.8...6...34..8.3..17...2...6.6....28....419..5....8..79";

    [Fact]
    public void Parse_reads_digits_and_empty_cells_row_by_row()
    {
        var grid = Grid.Parse(Classic);

        Assert.Equal(5, grid[0, 0]);
        Assert.Equal(3, grid[0, 1]);
        Assert.Equal(0, grid[0, 2]);
        Assert.Equal(6, grid[1, 0]);
        Assert.Equal(9, grid[8, 8]);
        Assert.Equal(30, grid.FilledCount);
    }

    [Fact]
    public void ToString_round_trips_and_writes_dots_for_empty_cells()
    {
        string withZeros = Classic.Replace('.', '0');
        string multiLine = string.Join("\n", Enumerable.Range(0, 9).Select(r => Classic.Substring(r * 9, 9)));

        Assert.Equal(Classic, Grid.Parse(Classic).ToString());
        Assert.Equal(Classic, Grid.Parse(withZeros).ToString());
        Assert.Equal(Classic, Grid.Parse(multiLine).ToString());
    }

    [Theory]
    [InlineData("53..7")]                    // too short
    [InlineData(Classic + "1")]              // too long
    [InlineData("x" + "................................................................................")] // bad character
    public void Parse_rejects_malformed_puzzles(string text)
    {
        Assert.Throws<FormatException>(() => Grid.Parse(text));
    }
}
