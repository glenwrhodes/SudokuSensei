using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SudokuSensei.App.Views;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Runs the app without a window: lays out the same MainView the window shows, renders it with
/// RenderTargetBitmap, and either checks the result or writes PNG frames. Never captures the screen.
/// </summary>
public static class HeadlessRunner
{
    public static int Run(LaunchOptions options)
    {
        try
        {
            return options.Mode switch
            {
                LaunchMode.Check => Check(options),
                LaunchMode.Frames => Frames(options),
                _ => throw new InvalidOperationException($"Not a headless mode: {options.Mode}"),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"FAILED: {ex}");
            return 1;
        }
    }

    private static int Check(LaunchOptions options)
    {
        BitmapSource frame = RenderFrame(options.Width, options.Height);
        InkStats stats = InkStats.Measure(frame);

        // A good frame is mostly paper with a real amount of ink on it.
        bool ok = stats.InkFraction > 0.002 && stats.PaperFraction > 0.25;
        Console.WriteLine($"check: rendered {frame.PixelWidth}x{frame.PixelHeight}, ink {stats.InkFraction:P2}, paper {stats.PaperFraction:P1} -> {(ok ? "OK" : "FAIL")}");
        return ok ? 0 : 1;
    }

    private static int Frames(LaunchOptions options)
    {
        string dir = Path.GetFullPath(options.FramesDir!);
        Directory.CreateDirectory(dir);

        // For now the "video" is a single still of the empty board.
        BitmapSource frame = RenderFrame(options.Width, options.Height);
        string path = Path.Combine(dir, "frame_00000.png");
        SavePng(frame, path);

        Console.WriteLine($"frames: wrote 1 frame to {dir}");
        return 0;
    }

    public static BitmapSource RenderFrame(int width, int height)
    {
        var view = new MainView();
        var size = new Size(width, height);
        view.Measure(size);
        view.Arrange(new Rect(size));
        view.UpdateLayout();

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        bitmap.Freeze();
        return bitmap;
    }

    private static void SavePng(BitmapSource frame, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    private readonly record struct InkStats(double InkFraction, double PaperFraction)
    {
        public static InkStats Measure(BitmapSource frame)
        {
            int w = frame.PixelWidth, h = frame.PixelHeight, stride = w * 4;
            var pixels = new byte[stride * h];
            frame.CopyPixels(pixels, stride, 0);

            long ink = 0, paper = 0;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                // BGRA
                double luma = 0.114 * pixels[i] + 0.587 * pixels[i + 1] + 0.299 * pixels[i + 2];
                if (luma < 90) ink++;
                else if (luma > 205) paper++;
            }

            double total = (double)w * h;
            return new InkStats(ink / total, paper / total);
        }
    }
}
