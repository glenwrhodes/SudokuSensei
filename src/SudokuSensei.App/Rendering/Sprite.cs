using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SudokuSensei.App.Rendering;

/// <summary>A pre-rendered bitmap and the pixel-aligned area it covers.</summary>
public sealed record Sprite(ImageSource Image, Rect Area)
{
    public void Draw(DrawingContext dc) => dc.DrawImage(Image, Area);

    /// <summary>
    /// Brush strokes are expensive to draw (soft halos, gradients, thousands of paper fibres) and
    /// never change once painted, so each piece is drawn once into a bitmap at the display's real
    /// pixel density. The bitmap's area is snapped to whole device pixels so it stays sharp.
    /// </summary>
    public static Sprite Rasterize(Drawing drawing, Rect area, DpiScale dpi)
    {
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

        var bitmap = new RenderTargetBitmap(Math.Max(1, right - left), Math.Max(1, bottom - top), 96 * sx, 96 * sy, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return new Sprite(bitmap, snapped);
    }

    /// <summary>A drawing's bounds with room for the soft ink edge.</summary>
    public static Rect Padded(Rect bounds, double by = 2)
    {
        bounds.Inflate(by, by);
        return bounds;
    }
}
