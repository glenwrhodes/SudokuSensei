using System.Globalization;

namespace SudokuSensei.App.Headless;

public enum LaunchMode
{
    Window,
    Check,
    Frames,
}

/// <summary>Command-line options. No arguments opens the normal window.</summary>
public sealed record LaunchOptions(LaunchMode Mode, string? FramesDir, string Script, int Width, int Height, string? Error)
{
    public static readonly IReadOnlyList<string> Scripts = new[] { "still", "solve" };

    public const string Usage =
        "Usage: SudokuSensei [--check] [--frames <dir> [--script <name>]] [--width <px>] [--height <px>]\n" +
        "  --check          start up, render one frame offscreen, exit 0 if it worked (no window)\n" +
        "  --frames <dir>   render frames offscreen and save them as numbered PNGs in <dir> at 30 fps\n" +
        "                   (no window; old frame_*.png files in <dir> are deleted first)\n" +
        "  --script <name>  what --frames films: still (one frame, the default) or solve\n" +
        "                   (the brute-force solver filling in the classic puzzle)\n" +
        "  --width/--height frame size for --check and --frames (default 1920x1080)";

    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        var mode = LaunchMode.Window;
        string? dir = null;
        string? script = null;
        int width = 1920, height = 1080;

        LaunchOptions Fail(string message) => new(LaunchMode.Window, null, "still", width, height, message);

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

        return new LaunchOptions(mode, dir, script ?? "still", width, height, null);
    }
}
