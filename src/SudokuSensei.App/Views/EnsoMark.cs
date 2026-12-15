namespace SudokuSensei.App.Views;

/// <summary>
/// A vermilion ensō around a cell. <paramref name="Progress"/> runs 0 to 1 as the brush goes
/// round; <paramref name="Opacity"/> fades the finished circle away.
/// </summary>
public readonly record struct EnsoMark(int Index, double Progress = 1, double Opacity = 1);
