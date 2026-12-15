using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Views;

/// <summary>A soft ink wash over a row, column or box. <paramref name="Opacity"/> fades it in and out.</summary>
public readonly record struct UnitWash(Unit Unit, double Opacity = 1);
