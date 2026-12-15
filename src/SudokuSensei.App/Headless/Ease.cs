namespace SudokuSensei.App.Headless;

/// <summary>Easing curves and frame timing shared by the scripts.</summary>
internal static class Ease
{
    /// <summary>Smoothstep: slow in, slow out. Clamps to 0-1.</summary>
    public static double Smooth(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Fast start, gentle stop. Clamps to 0-1.</summary>
    public static double Out(double t) => 1 - Math.Pow(1 - Math.Clamp(t, 0, 1), 2);

    /// <summary>Where frame <paramref name="f"/> falls inside the span [start, end), as 0-1.</summary>
    public static double Span(int f, int start, int end) => Math.Clamp((f - start + 1) / (double)(end - start), 0, 1);

    public static int Frames(double seconds) => (int)Math.Round(seconds * FrameWriter.Fps);
}
