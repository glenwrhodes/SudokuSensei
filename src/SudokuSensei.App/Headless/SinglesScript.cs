using SudokuSensei.App.Views;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films the human solver using naked singles on the classic puzzle. The pencil marks wash in
/// across the board; then, step after step, a vermilion ensō is brushed round a cell with one
/// mark left, the digit is written in, and that digit's marks fade from the cells around it.
/// The first steps are slow enough to follow; later ones speed up.
/// </summary>
internal static class SinglesScript
{
    private const int IntroFrames = 30;     // the bare puzzle
    private const int MarksInFrames = 45;   // pencil marks wash in
    private const int SettleFrames = 20;
    private const int HoldFrames = 60;      // the end, 2 s

    // One step at full length: brush the ensō, pause, write the digit, let the ensō fade.
    private const int EnsoFrames = 14, PauseFrames = 8, PlaceFrames = 12, FadeFrames = 8;

    public static string Run(Stage stage, FrameWriter writer)
    {
        BoardView board = stage.View.Board;
        Grid puzzle = board.Puzzle ?? throw new InvalidOperationException("The board has no puzzle.");

        Grid state = puzzle.Clone();           // what the solver knows
        state.FillCandidates();
        Grid shownMarks = state.Clone();       // what the board shows; lags the solver during a fade
        var entries = new Grid();
        var cellEffects = new Dictionary<int, CellEffect>();
        var markOpacity = new Dictionary<(int, int), double>();
        var ensos = new List<EnsoMark>();

        board.Entries = entries;
        board.Effects = cellEffects;
        board.Marks = null;

        void Film()
        {
            // Same objects, changed in place; setting them marks the board for redrawing.
            board.Entries = entries;
            board.Effects = cellEffects;
            board.MarkOpacity = markOpacity;
            board.Ensos = ensos;
            writer.Write(stage.Render());
        }

        for (int f = 0; f < IntroFrames; f++)
            Film();

        // The pencil marks wash in diagonally from the top-left corner.
        board.Marks = shownMarks;
        for (int f = 0; f < MarksInFrames; f++)
        {
            double p = (f + 1) / (double)MarksInFrames;
            for (int i = 0; i < Grid.CellCount; i++)
            {
                double delay = (Grid.RowOf(i) + Grid.ColumnOf(i)) / 16.0 * 0.6;
                double o = Smooth((p - delay) / 0.4);
                foreach (int d in shownMarks.CandidatesOf(i))
                    markOpacity[(i, d)] = o;
            }
            Film();
        }
        markOpacity.Clear();
        for (int f = 0; f < SettleFrames; f++)
            Film();

        var solver = new HumanSolver(new ITechnique[] { new NakedSingle() });
        var steps = new List<Step>();

        while (solver.NextStep(state) is { } step)
        {
            steps.Add(step);
            Placement placed = step.Placements[0];
            int cell = placed.Index;
            IReadOnlyList<Elimination> crossedOut = HumanSolver.Apply(state, step);

            double speed = Speed(steps.Count);
            int Scaled(int frames) => Math.Max(3, (int)Math.Round(frames * speed));

            // 1. Brush the ensō round the cell.
            int n = Scaled(EnsoFrames);
            for (int f = 0; f < n; f++)
            {
                ensos.Clear();
                ensos.Add(new EnsoMark(cell, EaseOut((f + 1) / (double)n)));
                Film();
            }

            for (int f = 0; f < Scaled(PauseFrames); f++)
                Film();

            // 2. Write the digit in as its own marks and the crossed-out marks around it fade.
            entries[cell] = placed.Digit;
            n = Scaled(PlaceFrames);
            for (int f = 0; f < n; f++)
            {
                double p = Smooth((f + 1) / (double)n);
                cellEffects[cell] = new CellEffect(p);
                foreach (int d in shownMarks.CandidatesOf(cell))
                    markOpacity[(cell, d)] = 1 - p;
                foreach (Elimination e in crossedOut)
                    markOpacity[(e.Index, e.Digit)] = 1 - p;
                Film();
            }
            cellEffects.Remove(cell);
            markOpacity.Clear();
            shownMarks = state.Clone();
            board.Marks = shownMarks;

            // 3. The ensō fades.
            n = Scaled(FadeFrames);
            for (int f = 0; f < n; f++)
            {
                ensos.Clear();
                ensos.Add(new EnsoMark(cell, 1, 1 - Smooth((f + 1) / (double)n)));
                Film();
            }
            ensos.Clear();
        }

        Film();
        writer.Hold(HoldFrames);

        int left = Grid.CellCount - state.FilledCount;
        string ending = left == 0 ? "solved" : $"stuck with {left} empty cells: no naked single left";
        return $"{steps.Count} naked singles, {ending}\n" +
               string.Join("\n", steps.Take(3).Select((s, k) => $"        step {k + 1}: {s.Explanation}"));
    }

    /// <summary>The first three steps at full length, then quicker, down to 30%.</summary>
    private static double Speed(int stepNumber) =>
        stepNumber <= 3 ? 1 : Math.Max(0.3, 1 - 0.1 * (stepNumber - 3));

    private static double Smooth(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static double EaseOut(double t) => 1 - Math.Pow(1 - Math.Clamp(t, 0, 1), 2);
}
