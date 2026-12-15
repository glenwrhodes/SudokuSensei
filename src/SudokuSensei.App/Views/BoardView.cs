using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
    private Grid? _entries;

    /// <summary>The puzzle; its digits are the givens, inked in dense sumi.</summary>
    public Grid? Puzzle
    {
        get => _puzzle;
        set
        {
            _puzzle = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Digits written into the puzzle's empty cells, inked lighter than the givens.
    /// Cells that hold a given are ignored here.
    /// </summary>
    public Grid? Entries
    {
        get => _entries;
        set
        {
            _entries = value;
            InvalidateVisual();
        }
    }

    private IReadOnlyDictionary<int, CellEffect>? _effects;

    /// <summary>
    /// Per-cell changes to how a digit is shown, for animations: fading it out, or turning it red.
    /// Cells not listed are drawn normally.
    /// </summary>
    public IReadOnlyDictionary<int, CellEffect>? Effects
    {
        get => _effects;
        set
        {
            _effects = value;
            InvalidateVisual();
        }
    }

    private Sprite? _board;
    private Size _cacheSize;
    private readonly Dictionary<(int Index, int Digit, DigitInk Ink), Sprite> _digits = new();

    protected override void OnRender(DrawingContext dc)
    {
        Size size = RenderSize;
        if (size.Width < 20 || size.Height < 20)
            return;

        if (_cacheSize != size)
        {
            _board = null;
            _digits.Clear();
            _cacheSize = size;
        }

        _board ??= Rasterize(BoardPainter.Paint(size, Seed), new Rect(size));
        _board.Draw(dc);

        if (_puzzle is null)
            return;

        var layout = BoardLayout.For(size);
        for (int i = 0; i < Grid.CellCount; i++)
        {
            int given = _puzzle[i];
            if (given != 0)
                DrawDigit(dc, layout, i, given, DigitInk.Given);
            else if (_entries is not null && _entries[i] != 0)
                DrawDigit(dc, layout, i, _entries[i], DigitInk.Guess);
        }
    }

    private void DrawDigit(DrawingContext dc, BoardLayout layout, int index, int digit, DigitInk ink)
    {
        if (_effects is null || !_effects.TryGetValue(index, out CellEffect effect))
        {
            Digit(layout, index, digit, ink).Draw(dc);
            return;
        }

        // Cross-fade between the digit's own ink and vermilion, all at the cell's opacity.
        double normal = effect.Opacity * (1 - effect.Vermilion);
        double red = effect.Opacity * effect.Vermilion;
        if (normal > 0.005)
        {
            dc.PushOpacity(normal);
            Digit(layout, index, digit, ink).Draw(dc);
            dc.Pop();
        }
        if (red > 0.005)
        {
            dc.PushOpacity(red);
            Digit(layout, index, digit, DigitInk.Vermilion).Draw(dc);
            dc.Pop();
        }
    }

    /// <summary>A pre-rendered bitmap and the pixel-aligned area it covers.</summary>
    private sealed record Sprite(ImageSource Image, Rect Area)
    {
        public void Draw(DrawingContext dc) => dc.DrawImage(Image, Area);
    }

    /// <summary>
    /// Brush strokes are expensive to draw (soft halos, gradients, thousands of paper fibres) and
    /// never change once painted, so each piece is drawn once into a bitmap at the display's real
    /// pixel density. The bitmap's area is snapped to whole device pixels so it stays sharp.
    /// </summary>
    private Sprite Rasterize(Drawing drawing, Rect area)
    {
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        double sx = dpi.DpiScaleX, sy = dpi.DpiScaleY;

        int left = (int)Math.Floor(area.Left * sx), top = (int)Math.Floor(area.Top * sy);
        int right = (int)Math.Ceiling(area.Right * sx), bottom = (int)Math.Ceiling(area.Bottom * sy);
        var snapped = new Rect(left / sx, top / sy, (right - left) / sx, (bottom - top) / sy);

        var visual = new DrawingVisual();
        using (DrawingContext dc = visual.RenderOpen())
        {
            dc.PushTransform(new TranslateTransform(-snapped.X, -snapped.Y));
            dc.DrawDrawing(drawing);
            dc.Pop();
        }

        var bitmap = new RenderTargetBitmap(right - left, bottom - top, 96 * sx, 96 * sy, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return new Sprite(bitmap, snapped);
    }

    /// <summary>Each digit is painted once per cell and ink, then reused frame after frame.</summary>
    private Sprite Digit(BoardLayout layout, int index, int digit, DigitInk ink)
    {
        var key = (index, digit, ink);
        if (!_digits.TryGetValue(key, out Sprite? sprite))
        {
            Drawing drawing = DigitPainter.Paint(layout, index, digit, ink, Seed);
            Rect area = drawing.Bounds;
            area.Inflate(2, 2); // room for the soft ink edge
            sprite = Rasterize(drawing, area);
            _digits[key] = sprite;
        }
        return sprite;
    }
}
