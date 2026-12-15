using System.Windows;
using System.Windows.Media;
using SudokuSensei.App.Rendering;

namespace SudokuSensei.App.Views;

/// <summary>
/// A single horizontal brush stroke, used as a rule under a heading. <see cref="Progress"/>
/// reveals it left to right, as if being brushed.
/// </summary>
public sealed class BrushRule : FrameworkElement
{
    public int Seed { get; set; } = 3;

    private double _progress = 1;

    public double Progress
    {
        get => _progress;
        set
        {
            _progress = Math.Clamp(value, 0, 1);
            InvalidateVisual();
        }
    }

    private Sprite? _stroke;
    private Size _cacheSize;

    protected override void OnRender(DrawingContext dc)
    {
        Size size = RenderSize;
        if (size.Width < 10 || size.Height < 4 || _progress <= 0)
            return;

        if (_stroke is null || _cacheSize != size)
        {
            var group = new DrawingGroup();
            using (DrawingContext g = group.Open())
            {
                double y = size.Height / 2;
                double width = Math.Min(size.Height * 0.55, 9);
                InkBrush.Draw(g, new Point(width, y), new Point(size.Width - width, y), width, InkBrush.Sumi, 0.85, new Random(Seed));
            }
            group.Freeze();
            _stroke = Sprite.Rasterize(group, new Rect(size), VisualTreeHelper.GetDpi(this));
            _cacheSize = size;
        }

        bool partial = _progress < 1;
        if (partial) dc.PushClip(new RectangleGeometry(new Rect(0, 0, size.Width * _progress, size.Height)));
        _stroke.Draw(dc);
        if (partial) dc.Pop();
    }
}
