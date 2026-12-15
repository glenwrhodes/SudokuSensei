using System.Globalization;

namespace SudokuSensei.App.Headless;

public enum LaunchMode
{
    Window,
    Check,
    Frames,
}

/// <summary>Command-line options. No arguments opens the normal window.</summary>
public sealed record LaunchOptions(LaunchMode Mode, string? FramesDir, string Script, int Seed, int Width, int Height, string? Error)
{
    public static readonly IReadOnlyList<string> Scripts = new[] { "still", "solve", "generate", "singles", "hints", "stuck", "grade", "play" };

    /// <summary>Scripts that work on a generated puzzle and so take --seed.</summary>
    public static readonly IReadOnlyList<string> SeededScripts = new[] { "generate", "hints", "stuck", "grade" };

    public const int DefaultSeed = 1;

    public const string Usage =
        "Usage: SudokuSensei [--check] [--frames <dir> [--script <name>] [--seed <n>]] [--width <px>] [--height <px>]\n" +
        "  --check          start up, render one frame offscreen, exit 0 if it worked (no window)\n" +
        "  --frames <dir>   render frames offscreen and save them as numbered PNGs in <dir> at 30 fps\n" +
        "                   (no window; old frame_*.png files in <dir> are deleted first)\n" +
        "  --script <name>  what --frames films:\n" +
        "                     still     one frame of the board (the default)\n" +
        "                     solve     the brute-force solver filling in the classic puzzle\n" +
        "                     generate  a full grid emptied into a new puzzle\n" +
        "                     singles   pencil marks, then naked singles circled and filled in\n" +
        "                     hints     the first 6 hints on a generated puzzle, explained in the panel\n" +
        "                     stuck     singles race to a dead end, then the first harder step, slowly\n" +
        "                     grade     7 candidate puzzles solved fast and stamped Easy/Medium/Hard/Rejected\n" +
        "                     play      the app in use: New Hard, typing (one mistake), Hint up to a pointing pair\n" +
        "  --seed <n>       which puzzle generate, hints and stuck use, or grade's first candidate\n" +
        "                   (default 1); same seed, same puzzle. hints only uses puzzles it can explain.\n" +
        "  --width/--height frame size for --check and --frames (default 1920x1080)";

    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        var mode = LaunchMode.Window;
        string? dir = null;
        string? script = null;
        int? seed = null;
        int width = 1920, height = 1080;

        LaunchOptions Fail(string message) => new(LaunchMode.Window, null, "still", DefaultSeed, width, height, message);

        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            switch (arg)
            {
                case "--check":
                    mode = LaunchMode.Check;
                    break;
                case "--frames":
                    if (i + 1 >= args.Count) return Fail("--frames needs a directory.");
                    mode = LaunchMode.Frames;
                    dir = args[++i];
                    break;
                case "--script":
                    if (i + 1 >= args.Count || !Scripts.Contains(args[i + 1]))
                        return Fail($"--script needs one of: {string.Join(", ", Scripts)}.");
                    script = args[++i];
                    break;
                case "--seed":
                    if (i + 1 >= args.Count || !int.TryParse(args[i + 1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int s))
                        return Fail("--seed needs a whole number.");
                    seed = s;
                    i++;
                    break;
                case "--width":
                case "--height":
                    if (i + 1 >= args.Count || !int.TryParse(args[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int px) || px < 200 || px > 8192)
                        return Fail($"{arg} needs a pixel size between 200 and 8192.");
                    i++;
                    if (arg == "--width") width = px; else height = px;
                    break;
                default:
                    return Fail($"Unknown argument: {arg}");
            }
        }

        if (script is not null && mode != LaunchMode.Frames)
            return Fail("--script only works with --frames.");
        if (seed is not null && (script is null || !SeededScripts.Contains(script)))
            return Fail($"--seed only works with --frames <dir> --script {string.Join(" or ", SeededScripts)}.");

        return new LaunchOptions(mode, dir, script ?? "still", seed ?? DefaultSeed, width, height, null);
    }
}
