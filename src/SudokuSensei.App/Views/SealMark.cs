namespace SudokuSensei.App.Views;

/// <summary>
/// A seal stamped across the board. <paramref name="Progress"/> runs 0 to 1 as it is pressed
/// down (it drops in slightly large and settles); <paramref name="Opacity"/> fades it away.
/// </summary>
public readonly record struct SealMark(string Text, bool Red, double Progress = 1, double Opacity = 1);
