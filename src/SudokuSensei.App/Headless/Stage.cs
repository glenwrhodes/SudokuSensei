using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SudokuSensei.App.Views;

namespace SudokuSensei.App.Headless;

/// <summary>
/// The app's MainView laid out offscreen at a fixed size, ready to be rendered again and again as
/// a script changes it. Nothing here touches the screen.
/// </summary>
internal sealed class Stage
{
    private readonly RenderTargetBitmap _bitmap;

    public Stage(int width, int height)
    {
        View = new MainView();
        var size = new Size(width, height);
        View.Measure(size);
        View.Arrange(new Rect(size));
        _bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
    }

    public MainView View { get; }

    /// <summary>
    /// Renders the view as it is now. The bitmap is reused, so save or copy it before the next call.
    /// </summary>
    public BitmapSource Render()
    {
        _renderTimer.Start();
        View.UpdateLayout(); // runs any pending OnRender after the script's changes
        _bitmap.Clear();
        _bitmap.Render(View);
        _renderTimer.Stop();
        return _bitmap;
    }

    /// <summary>Time spent laying out and rendering frames.</summary>
    public TimeSpan RenderTime => _renderTimer.Elapsed;

    private readonly System.Diagnostics.Stopwatch _renderTimer = new();
}
