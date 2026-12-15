using System.Windows;
using System.Windows.Media;
using SudokuSensei.App.Rendering;

namespace SudokuSensei.App.Views;

/// <summary>
/// The rice-paper sheet with its brush-drawn grid. Painted with DrawingContext so it renders
/// identically on screen and offscreen.
/// </summary>
public sealed class BoardView : FrameworkElement
{
    /// <summary>Seed for paper texture and stroke wobble, so every run looks the same.</summary>
    public int Seed { get; set; } = 7;

    private Drawing? _cache;
    private Size _cacheSize;

    protected override void OnRender(DrawingContext dc)
    {
        Size size = RenderSize;
        if (size.Width < 20 || size.Height < 20)
            return;

        if (_cache is null || _cacheSize != size)
        {
            _cache = BoardPainter.Paint(size, Seed);
            _cacheSize = size;
        }

        dc.DrawDrawing(_cache);
    }
}
