using System.Windows;
using System.Windows.Media;
using SudokuSensei.App.Rendering;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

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

    private Grid? _marks;
    private IReadOnlyDictionary<(int Index, int Digit), double>? _markOpacity;
    private IReadOnlyList<EnsoMark>? _ensos;

    /// <summary>
    /// Whose pencil marks to draw: each cell's candidate digits, small and light. Cells holding a
    /// given never show marks.
    /// </summary>
    public Grid? Marks
    {
        get => _marks;
        set
        {
            _marks = value;
            InvalidateVisual();
        }
    }

    /// <summary>Opacity of individual pencil marks, for fading them in and out. Unlisted marks are fully inked.</summary>
    public IReadOnlyDictionary<(int Index, int Digit), double>? MarkOpacity
    {
        get => _markOpacity;
        set
        {
            _markOpacity = value;
            InvalidateVisual();
        }
    }

    /// <summary>Vermilion circles drawn around cells, on top of everything else.</summary>
    public IReadOnlyList<EnsoMark>? Ensos
    {
        get => _ensos;
        set
        {
            _ensos = value;
            InvalidateVisual();
        }
    }

    private Sprite? _board;
    private Size _cacheSize;
    private readonly Dictionary<(int Index, int Digit, DigitInk Ink), Sprite> _digits = new();
    private readonly Dictionary<(int Index, int Digit), Sprite> _markSprites = new();
    private readonly Dictionary<(int Index, int Digit), Drawing> _markDrawings = new();
    private readonly Dictionary<(int Index, int Mask), Sprite> _cellMarkSprites = new();
    private readonly Dictionary<int, Sprite> _ensoSprites = new();
    private readonly Dictionary<Unit, Sprite> _washSprites = new();
    private readonly Dictionary<int, Sprite> _cellGlowSprites = new();
    private readonly Dictionary<(int Index, int Digit), Sprite> _strikeSprites = new();

    private readonly Dictionary<(string Text, bool Red), Sprite> _sealSprites = new();

    private double _contentOpacity = 1;
    private SealMark? _seal;
    private int? _selected;
    private readonly Dictionary<int, Sprite> _selectionSprites = new();

    /// <summary>The cell the player has selected, shown with a firmer wash.</summary>
    public int? SelectedCell
    {
        get => _selected;
        set
        {
            _selected = value;
            InvalidateVisual();
        }
    }

    /// <summary>The cell under a point in this element's coordinates, or null if the point is off the grid.</summary>
    public int? CellAt(Point point)
    {
        var layout = BoardLayout.For(RenderSize);
        Rect g = layout.Grid;
        if (!g.Contains(point))
            return null;
        int column = Math.Min(8, (int)((point.X - g.Left) / layout.Cell));
        int row = Math.Min(8, (int)((point.Y - g.Top) / layout.Cell));
        return row * Grid.Size + column;
    }

    /// <summary>The centre of a cell in this element's coordinates.</summary>
    public Point CellCentre(int index)
    {
        Rect r = BoardLayout.For(RenderSize).CellRect(index / Grid.Size, index % Grid.Size);
        return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
    }

    /// <summary>Fades everything written on the paper (not the paper and grid), for clearing the sheet.</summary>
    public double ContentOpacity
    {
        get => _contentOpacity;
        set
        {
            _contentOpacity = Math.Clamp(value, 0, 1);
            InvalidateVisual();
        }
    }

    /// <summary>A seal stamped across the board, such as a puzzle's grade.</summary>
    public SealMark? Seal
    {
        get => _seal;
        set
        {
            _seal = value;
            InvalidateVisual();
        }
    }

    private IReadOnlyDictionary<int, double>? _cellGlows;
    private IReadOnlyDictionary<(int Index, int Digit), double>? _strikes;

    /// <summary>Cells lit with a warm wash, by opacity: the cells a step is built on, such as a pair.</summary>
    public IReadOnlyDictionary<int, double>? CellGlows
    {
        get => _cellGlows;
        set
        {
            _cellGlows = value;
            InvalidateVisual();
        }
    }

    /// <summary>
    /// Pencil marks being struck through in red, by how far the stroke has been drawn (0-1).
    /// A strike fades along with its mark's opacity.
    /// </summary>
    public IReadOnlyDictionary<(int Index, int Digit), double>? Strikes
    {
        get => _strikes;
        set
        {
            _strikes = value;
            InvalidateVisual();
        }
    }

    private IReadOnlyList<UnitWash>? _washes;

    /// <summary>Soft ink washes over rows, columns or boxes, to show where a hint is looking.</summary>
    public IReadOnlyList<UnitWash>? Washes
    {
        get => _washes;
        set
        {
            _washes = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        Size size = RenderSize;
        if (size.Width < 20 || size.Height < 20)
            return;

        if (_cacheSize != size)
        {
            _board = null;
            _digits.Clear();
            _markSprites.Clear();
            _markDrawings.Clear();
            _cellMarkSprites.Clear();
            _ensoSprites.Clear();
            _washSprites.Clear();
            _cellGlowSprites.Clear();
            _strikeSprites.Clear();
            _sealSprites.Clear();
            _selectionSprites.Clear();
            _cacheSize = size;
        }

        _board ??= Rasterize(BoardPainter.Paint(size, Seed), new Rect(size));
        _board.Draw(dc);

        if (_puzzle is null)
            return;

        var layout = BoardLayout.For(size);

        if (_contentOpacity <= 0.005)
            return;
        bool fadingContent = _contentOpacity < 0.995;
        if (fadingContent) dc.PushOpacity(_contentOpacity);
        DrawContent(dc, layout);
        if (fadingContent) dc.Pop();
    }

    /// <summary>Everything written on the paper: washes, marks, digits, circles and the seal.</summary>
    private void DrawContent(DrawingContext dc, BoardLayout layout)
    {
        // Washes go under everything written on the paper, like a tint brushed on first.
        if (_washes is not null)
            foreach (UnitWash wash in _washes)
                DrawWash(dc, layout, wash);

        if (_cellGlows is not null)
            foreach ((int index, double opacity) in _cellGlows)
                DrawCellGlow(dc, layout, index, opacity);

        if (_selected is int selected)
        {
            if (!_selectionSprites.TryGetValue(selected, out Sprite? sprite))
            {
                Drawing drawing = WashPainter.PaintSelection(layout, selected, Seed);
                sprite = Rasterize(drawing, Sprite.Padded(drawing.Bounds, 4));
                _selectionSprites[selected] = sprite;
            }
            sprite.Draw(dc);
        }

        if (_marks is not null)
            DrawMarks(dc, layout, _marks);

        if (_strikes is not null)
            foreach (((int index, int digit), double progress) in _strikes)
                DrawStrike(dc, layout, index, digit, progress);

        for (int i = 0; i < Grid.CellCount; i++)
        {
            int given = _puzzle![i];
            if (given != 0)
                DrawDigit(dc, layout, i, given, DigitInk.Given);
            else if (_entries is not null && _entries[i] != 0)
                DrawDigit(dc, layout, i, _entries[i], DigitInk.Guess);
        }

        if (_ensos is not null)
            foreach (EnsoMark enso in _ensos)
                DrawEnso(dc, layout, enso);

        if (_seal is { } seal)
            DrawSeal(dc, layout, seal);
    }

    private void DrawSeal(DrawingContext dc, BoardLayout layout, SealMark seal)
    {
        if (seal.Progress <= 0 || seal.Opacity <= 0.005)
            return;

        var key = (seal.Text, seal.Red);
        if (!_sealSprites.TryGetValue(key, out Sprite? sprite))
        {
            Drawing drawing = SealPainter.Paint(layout, seal.Text, seal.Red ? SealPainter.Red : SealPainter.Ink, Seed);
            sprite = Rasterize(drawing, Padded(drawing.Bounds));
            _sealSprites[key] = sprite;
        }

        // Pressed down: it drops in a little large and faint, and settles at full strength.
        double p = Math.Clamp(seal.Progress, 0, 1);
        double scale = 1 + 0.3 * Math.Pow(1 - p, 2);
        double opacity = Math.Min(1, p * 1.6) * seal.Opacity;
        Rect a = sprite.Area;
        dc.PushTransform(new ScaleTransform(scale, scale, a.X + a.Width / 2, a.Y + a.Height / 2));
        dc.PushOpacity(opacity);
        sprite.Draw(dc);
        dc.Pop();
        dc.Pop();
    }

    private void DrawMarks(DrawingContext dc, BoardLayout layout, Grid marks)
    {
        // Cells with a mark being faded are drawn mark by mark; the rest use one image per cell.
        var fading = new HashSet<int>();
        if (_markOpacity is not null)
            foreach ((int index, _) in _markOpacity.Keys)
                fading.Add(index);

        for (int i = 0; i < Grid.CellCount; i++)
        {
            int mask = marks.CandidateMask(i);
            if (_puzzle![i] != 0 || mask == 0)
                continue;

            if (!fading.Contains(i))
            {
                CellMarks(layout, i, mask).Draw(dc);
                continue;
            }

            foreach (int digit in Grid.Digits(mask))
            {
                double opacity = _markOpacity!.TryGetValue((i, digit), out double o) ? o : 1;
                if (opacity <= 0.005)
                    continue;

                if (!_markSprites.TryGetValue((i, digit), out Sprite? sprite))
                {
                    Drawing drawing = MarkDrawing(layout, i, digit);
                    sprite = Rasterize(drawing, Padded(drawing.Bounds));
                    _markSprites[(i, digit)] = sprite;
                }

                if (opacity < 0.995) dc.PushOpacity(opacity);
                sprite.Draw(dc);
                if (opacity < 0.995) dc.Pop();
            }
        }
    }

    /// <summary>All of a cell's marks as one image: one draw call instead of up to nine.</summary>
    private Sprite CellMarks(BoardLayout layout, int index, int mask)
    {
        if (!_cellMarkSprites.TryGetValue((index, mask), out Sprite? sprite))
        {
            var group = new DrawingGroup();
            foreach (int digit in Grid.Digits(mask))
                group.Children.Add(MarkDrawing(layout, index, digit));
            group.Freeze();
            sprite = Rasterize(group, Padded(group.Bounds));
            _cellMarkSprites[(index, mask)] = sprite;
        }
        return sprite;
    }

    private Drawing MarkDrawing(BoardLayout layout, int index, int digit)
    {
        if (!_markDrawings.TryGetValue((index, digit), out Drawing? drawing))
        {
            drawing = DigitPainter.PaintMark(layout, index, digit, Seed);
            _markDrawings[(index, digit)] = drawing;
        }
        return drawing;
    }

    private void DrawEnso(DrawingContext dc, BoardLayout layout, EnsoMark enso)
    {
        if (enso.Progress <= 0 || enso.Opacity <= 0.005)
            return;

        if (!_ensoSprites.TryGetValue(enso.Index, out Sprite? sprite))
        {
            Drawing drawing = EnsoPainter.Paint(layout, enso.Index, Seed);
            sprite = Rasterize(drawing, Padded(drawing.Bounds));
            _ensoSprites[enso.Index] = sprite;
        }

        bool partial = enso.Progress < 1;
        if (partial) dc.PushClip(EnsoPainter.RevealClip(layout, enso.Index, enso.Progress));
        if (enso.Opacity < 0.995) dc.PushOpacity(enso.Opacity);
        sprite.Draw(dc);
        if (enso.Opacity < 0.995) dc.Pop();
        if (partial) dc.Pop();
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

    private Sprite Rasterize(Drawing drawing, Rect area) =>
        Sprite.Rasterize(drawing, area, VisualTreeHelper.GetDpi(this));

    private static Rect Padded(Rect bounds) => Sprite.Padded(bounds);

    /// <summary>Each digit is painted once per cell and ink, then reused frame after frame.</summary>
    private Sprite Digit(BoardLayout layout, int index, int digit, DigitInk ink)
    {
        var key = (index, digit, ink);
        if (!_digits.TryGetValue(key, out Sprite? sprite))
        {
            Drawing drawing = DigitPainter.Paint(layout, index, digit, ink, Seed);
            sprite = Rasterize(drawing, Padded(drawing.Bounds));
            _digits[key] = sprite;
        }
        return sprite;
    }

    private void DrawCellGlow(DrawingContext dc, BoardLayout layout, int index, double opacity)
    {
        if (opacity <= 0.005)
            return;
        if (!_cellGlowSprites.TryGetValue(index, out Sprite? sprite))
        {
            Drawing drawing = WashPainter.PaintCell(layout, index, Seed);
            sprite = Rasterize(drawing, Sprite.Padded(drawing.Bounds, 4));
            _cellGlowSprites[index] = sprite;
        }
        if (opacity < 0.995) dc.PushOpacity(opacity);
        sprite.Draw(dc);
        if (opacity < 0.995) dc.Pop();
    }

    private void DrawStrike(DrawingContext dc, BoardLayout layout, int index, int digit, double progress)
    {
        double opacity = _markOpacity is not null && _markOpacity.TryGetValue((index, digit), out double o) ? o : 1;
        if (progress <= 0 || opacity <= 0.005)
            return;

        if (!_strikeSprites.TryGetValue((index, digit), out Sprite? sprite))
        {
            Drawing drawing = DigitPainter.PaintStrike(layout, index, digit, Seed);
            sprite = Rasterize(drawing, Padded(drawing.Bounds));
            _strikeSprites[(index, digit)] = sprite;
        }

        // The slash is drawn from the left, so reveal it left to right.
        bool partial = progress < 1;
        if (partial)
        {
            Rect a = sprite.Area;
            dc.PushClip(new RectangleGeometry(new Rect(a.X, a.Y, a.Width * Math.Clamp(progress, 0, 1), a.Height)));
        }
        if (opacity < 0.995) dc.PushOpacity(opacity);
        sprite.Draw(dc);
        if (opacity < 0.995) dc.Pop();
        if (partial) dc.Pop();
    }

    private void DrawWash(DrawingContext dc, BoardLayout layout, UnitWash wash)
    {
        if (wash.Opacity <= 0.005)
            return;

        if (!_washSprites.TryGetValue(wash.Unit, out Sprite? sprite))
        {
            Drawing drawing = WashPainter.Paint(layout, wash.Unit, Seed);
            sprite = Rasterize(drawing, Sprite.Padded(drawing.Bounds, 4));
            _washSprites[wash.Unit] = sprite;
        }

        if (wash.Opacity < 0.995) dc.PushOpacity(wash.Opacity);
        sprite.Draw(dc);
        if (wash.Opacity < 0.995) dc.Pop();
    }
}
