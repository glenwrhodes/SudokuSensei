using System.Windows;
using System.Windows.Media;
using SudokuSensei.App.Rendering;
using SudokuSensei.Core;

namespace SudokuSensei.App.Views;

/// <summary>
/// The rice-paper sheet with its brush-drawn grid and digits. Painted with DrawingContext so it
/// renders identically on screen and offscreen.
/// </summary>
public sealed class BoardView : FrameworkElement
{
    /// <summary>Seed for paper texture and stroke wobble, so every run looks the same.</summary>
    public int Seed { get; set; } = 7;

    private Grid? _puzzle;

    /// <summary>The puzzle whose digits are inked on the board.</summary>
    public Grid? Puzzle
    {
        get => _puzzle;
        set
        {
            _puzzle = value;
            _digits = null;
            InvalidateVisual();
        }
    }

    private Drawing? _board;
    private Drawing? _digits;
    private Size _cacheSize;

    protected override void OnRender(DrawingContext dc)
    {
        Size size = RenderSize;
        if (size.Width < 20 || size.Height < 20)
            return;

        if (_cacheSize != size)
        {
            _board = null;
            _digits = null;
            _cacheSize = size;
        }

        _board ??= BoardPainter.Paint(size, Seed);
        dc.DrawDrawing(_board);

        if (_puzzle is not null)
        {
            _digits ??= DigitPainter.Paint(size, _puzzle, Seed);
            dc.DrawDrawing(_digits);
        }
    }
}
