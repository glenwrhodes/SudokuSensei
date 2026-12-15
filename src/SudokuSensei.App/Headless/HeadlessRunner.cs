using System.Windows.Media.Imaging;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Runs the app without a window: lays out the same MainView the window shows, renders it with
/// RenderTargetBitmap, and either checks the result or writes PNG frames. Never captures the screen.
/// </summary>
public static class HeadlessRunner
{
    public static int Run(LaunchOptions options)
    {
        PowerThrottling.OptOut();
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
        var stage = new Stage(options.Width, options.Height);

        // Start a game the way the window does (but generating in the foreground), take a hint and
        // carry it out, so the check covers the game wiring as well as drawing.
        var game = new Game.GameController(stage.View, new Random(1)) { GenerateInBackground = false };
        game.NewPuzzle(Core.Human.Difficulty.Easy);
        game.PressHint();
        game.PressHint();
        bool played = game.Session is { } session && session.Entries.FilledCount == 1;

        BitmapSource frame = stage.Render();
        InkStats stats = InkStats.Measure(frame);

        // A good frame is mostly paper with a real amount of ink on it.
        bool ok = played && stats.InkFraction > 0.002 && stats.PaperFraction > 0.25;
        Console.WriteLine($"check: new Easy puzzle, one hint carried out: {(played ? "yes" : "NO")}; " +
                          $"rendered {frame.PixelWidth}x{frame.PixelHeight}, ink {stats.InkFraction:P2}, paper {stats.PaperFraction:P1} -> {(ok ? "OK" : "FAIL")}");
        return ok ? 0 : 1;
    }

    private static int Frames(LaunchOptions options)
    {
        var stage = new Stage(options.Width, options.Height);
        var writer = new FrameWriter(options.FramesDir!);

        string summary = options.Script switch
        {
            "still" => Still(stage, writer),
            "solve" => SolveScript.Run(stage, writer),
            "generate" => GenerateScript.Run(stage, writer, options.Seed),
            "singles" => SinglesScript.Run(stage, writer),
            "hints" => HintsScript.Run(stage, writer, options.Seed),
            "stuck" => StuckScript.Run(stage, writer, options.Seed),
            "grade" => GradeScript.Run(stage, writer, options.Seed),
            "play" => PlayScript.Run(stage, writer),
            _ => throw new InvalidOperationException($"Unknown script: {options.Script}"),
        };
        writer.Finish();

        Console.WriteLine($"frames: script '{options.Script}' wrote {writer.Count} frame{(writer.Count == 1 ? "" : "s")} ({writer.Seconds:0.0} s at {FrameWriter.Fps} fps) to {writer.OutputDirectory}");
        // Explanations use no-break spaces ("row 5"); consoles may not show them, so print plain ones.
        Console.WriteLine($"        {summary.Replace(' ', ' ')}");
        Console.WriteLine($"        rendering {stage.RenderTime.TotalSeconds:0.0} s, handing frames to the PNG encoders {writer.SaveTime.TotalSeconds:0.0} s");
        return 0;
    }

    private static string Still(Stage stage, FrameWriter writer)
    {
        writer.Write(stage.Render());
        return "a single still of the board";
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
