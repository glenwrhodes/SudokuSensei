using SudokuSensei.App.Views;
using SudokuSensei.Core;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films the generator: it opens on the full solved grid, then goes through every attempt to
/// remove a symmetric pair. A pair that can go fades out. A pair whose removal would allow a
/// second solution starts to fade, flashes red, and settles back into black ink. Ends on the
/// finished puzzle, held for a moment.
/// </summary>
internal static class GenerateScript
{
    public const double IntroSeconds = 1;
    public const double TotalSeconds = 17;   // intro plus every attempt
    public const double HoldSeconds = 2;

    /// <summary>A kept pair has more to show than a removal, so it gets this many times as long.</summary>
    private const double KeptWeight = 2.2;

    public static string Run(Stage stage, FrameWriter writer, int seed)
    {
        var steps = new List<GeneratorStep>();
        GeneratedPuzzle generated = Generator.Generate(seed, steps.Add);

        BoardView board = stage.View.Board;
        Grid shown = generated.Solution.Clone();
        var effects = new Dictionary<int, CellEffect>();
        board.Entries = null;
        board.Puzzle = shown;
        board.Effects = effects;

        void Film()
        {
            board.Puzzle = shown;     // same grids, changed in place; this marks the board for redrawing
            board.Effects = effects;
            writer.Write(stage.Render());
        }

        int intro = Frames(IntroSeconds);
        for (int f = 0; f < intro; f++)
            Film();

        // Share the remaining frames out between the attempts, rounding as we go so the total is exact.
        int budget = Frames(TotalSeconds) - intro;
        double totalWeight = steps.Sum(s => s.Kept ? KeptWeight : 1);
        double used = 0;
        int framesSoFar = 0;

        foreach (GeneratorStep step in steps)
        {
            used += step.Kept ? KeptWeight : 1;
            int end = (int)Math.Round(used / totalWeight * budget);
            int frames = Math.Max(1, end - framesSoFar);
            framesSoFar += frames;

            for (int f = 0; f < frames; f++)
            {
                double p = (f + 1) / (double)frames;
                CellEffect look = step.Kept ? KeptLook(p) : RemovedLook(p);
                effects[step.First] = look;
                effects[step.Second] = look;
                Film();
            }

            effects.Remove(step.First);
            effects.Remove(step.Second);
            if (!step.Kept)
            {
                shown[step.First] = 0;
                shown[step.Second] = 0;
            }
        }

        // The last attempt's final frame already shows the finished puzzle; hold it.
        if (shown.ToString() != generated.Puzzle.ToString())
            throw new InvalidOperationException("The last frame does not show the generated puzzle.");
        writer.Hold(Frames(HoldSeconds));

        int kept = steps.Count(s => s.Kept);
        return $"seed {seed}: {generated.Puzzle.FilledCount} clues; {steps.Count - kept} pairs removed, {kept} had to stay\n" +
               $"        puzzle   {generated.Puzzle}\n" +
               $"        solution {generated.Solution}";
    }

    /// <summary>The ink lifts off the paper and is gone.</summary>
    private static CellEffect RemovedLook(double p) => new(1 - Smooth(p));

    /// <summary>
    /// Starts to fade as if it were going, flashes vermilion at full strength, holds, then
    /// settles back into its own black ink.
    /// </summary>
    private static CellEffect KeptLook(double p)
    {
        if (p < 0.3)
            return new CellEffect(1 - 0.65 * Smooth(p / 0.3));                    // fading...
        if (p < 0.4)
        {
            double t = Smooth((p - 0.3) / 0.1);
            return new CellEffect(0.35 + 0.65 * t, t);                            // ...caught: red
        }
        if (p < 0.7)
            return new CellEffect(1, 1);                                          // hold the red
        return new CellEffect(1, 1 - Smooth((p - 0.7) / 0.3));                    // back to black
    }

    private static double Smooth(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static int Frames(double seconds) => (int)Math.Round(seconds * FrameWriter.Fps);
}
