using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Saves frames as frame_00000.png, frame_00001.png, ... for a 30 fps video. PNG encoding runs on
/// background threads while the next frame renders; call <see cref="Finish"/> before reporting.
/// </summary>
internal sealed class FrameWriter
{
    public const int Fps = 30;

    private readonly string _dir;
    private readonly List<Task> _pending = new();
    private readonly SemaphoreSlim _slots = new(Math.Max(2, Environment.ProcessorCount - 1));
    private readonly Stopwatch _captureTimer = new();
    private Task? _lastWrite;
    private string? _lastPath;

    public FrameWriter(string dir)
    {
        _dir = Path.GetFullPath(dir);
        Directory.CreateDirectory(_dir);

        // Leftovers from a longer earlier run would end up in the video.
        foreach (string old in Directory.GetFiles(_dir, "frame_*.png"))
            File.Delete(old);
    }

    public string OutputDirectory => _dir;

    public int Count { get; private set; }

    public double Seconds => Count / (double)Fps;

    /// <summary>Time the render thread spent copying frames out and waiting for a free encoder.</summary>
    public TimeSpan SaveTime => _captureTimer.Elapsed;

    public void Write(BitmapSource frame)
    {
        _captureTimer.Start();

        // Copy the pixels out now: the stage reuses its bitmap for the next frame.
        int stride = frame.PixelWidth * 4;
        var pixels = new byte[stride * frame.PixelHeight];
        frame.CopyPixels(pixels, stride, 0);
        BitmapSource copy = BitmapSource.Create(frame.PixelWidth, frame.PixelHeight, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        copy.Freeze();

        string path = NextPath();
        _slots.Wait();
        _captureTimer.Stop();

        _lastPath = path;
        _lastWrite = Task.Run(() =>
        {
            try
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(copy));
                using var stream = File.Create(path);
                encoder.Save(stream);
            }
            finally
            {
                _slots.Release();
            }
        });
        _pending.Add(_lastWrite);
    }

    /// <summary>Repeats the last frame; a copy of the file is much faster than encoding it again.</summary>
    public void Hold(int frames)
    {
        if (_lastWrite is null || _lastPath is null)
            throw new InvalidOperationException("Nothing to hold: no frame written yet.");
        _lastWrite.GetAwaiter().GetResult();
        for (int i = 0; i < frames; i++)
            File.Copy(_lastPath, NextPath());
    }

    /// <summary>Waits until every frame is on disk; rethrows the first encoding error.</summary>
    public void Finish() => Task.WhenAll(_pending).GetAwaiter().GetResult();

    private string NextPath() => Path.Combine(_dir, $"frame_{Count++:D5}.png");
}
