namespace SudokuSensei.App.Views;

/// <summary>
/// How one cell's digit is shown during an animation.
/// <paramref name="Opacity"/>: 1 is fully inked, 0 is gone.
/// <paramref name="Vermilion"/>: 0 is the digit's own ink, 1 is fully red, in between cross-fades.
/// </summary>
public readonly record struct CellEffect(double Opacity, double Vermilion = 0);
