using System.Windows;
using System.Windows.Media;
using SudokuSensei.App.Rendering;

namespace SudokuSensei.App.Views;

/// <summary>A sheet of rice paper filling the element, with room left round it for its shadow.</summary>
public sealed class PaperView : FrameworkElement
{
    public int Seed { get; set; } = 23;

    private Sprite? _sheet;
    private Size _cacheSize;

    protected override void OnRender(DrawingContext dc)
    {
        Size size = RenderSize;
        if (size.Width < 40 || size.Height < 40)
            return;

        if (_sheet is null || _cacheSize != size)
        {
            var group = new DrawingGroup();
            using (DrawingContext g = group.Open())
                RicePaper.Draw(g, new Rect(4, 4, size.Width - 16, size.Height - 16), new Random(Seed));
            group.Freeze();
            _sheet = Sprite.Rasterize(group, new Rect(size), VisualTreeHelper.GetDpi(this));
            _cacheSize = size;
        }
        _sheet.Draw(dc);
    }
}
