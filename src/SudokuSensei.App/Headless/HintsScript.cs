using SudokuSensei.App.Views;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films the sensei giving hints on a generated puzzle. After the pencil marks wash in, each step
/// washes the units it reasons about, brushes an ensō round its cell, writes the technique and
/// explanation in the panel, holds long enough to read, then writes the digit in.
/// </summary>
internal static class HintsScript
{
    public const int StepsShown = 6;

    // One step lasts 4 seconds (120 frames). Frame numbers within the step:
    private const int StepFrames = 120;
    private const int ClearEnd = 8;        // the previous hint's text fades out
    private const int WashEnd = 12;        // the wash fades in
    private const int TitleStart = 8, TitleEnd = 20;
    private const int EnsoStart = 12, EnsoEnd = 28;
    private const int BodyStart = 20, BodyEnd = 56;   // the explanation is written in
    private const int PlaceStart = 96, PlaceEnd = 108;
    private const int FadeStart = 104;     // wash and ensō fade to the end of the step

    public static string Run(Stage stage, FrameWriter writer, int seed)
    {
        // Only puzzles the sensei can explain all the way through are handed out.
        GeneratedPuzzle generated = Generator.GenerateExplainable(seed).Generated;
        BoardView board = stage.View.Board;
        HintPanel panel = stage.View.Hints;

        Grid state = generated.Puzzle.Clone();
        state.FillCandidates();
        Grid shownMarks = state.Clone();
        var entries = new Grid();
        var cellEffects = new Dictionary<int, CellEffect>();
        var markOpacity = new Dictionary<(int, int), double>();
        var ensos = new List<EnsoMark>();
        var washes = new List<UnitWash>();

        board.Puzzle = generated.Puzzle;
        board.Entries = entries;
        board.Marks = null;

        void Film()
        {
            // Same objects, changed in place; setting them marks the board for redrawing.
            board.Entries = entries;
            board.Effects = cellEffects;
            board.MarkOpacity = markOpacity;
            board.Ensos = ensos;
            board.Washes = washes;
            writer.Write(stage.Render());
        }

        // Intro: the new puzzle and what the sensei will do, then the pencil marks wash in.
        panel.Show("Sudoku Sensei", "A new puzzle",
            $"{generated.Puzzle.FilledCount} clues, one solution. Each hint is the simplest step a person could take next, " +
            "and the reason for it.",
            $"Seed {seed}");
        for (int f = 0; f < Ease.Frames(1.5); f++)
            Film();

        board.Marks = shownMarks;
        int marksIn = Ease.Frames(1.5);
        for (int f = 0; f < marksIn; f++)
        {
            double p = (f + 1) / (double)marksIn;
            for (int i = 0; i < Grid.CellCount; i++)
            {
                double o = Ease.Smooth((p - (Grid.RowOf(i) + Grid.ColumnOf(i)) / 16.0 * 0.6) / 0.4);
                foreach (int d in shownMarks.CandidatesOf(i))
                    markOpacity[(i, d)] = o;
            }
            Film();
        }
        markOpacity.Clear();
        for (int f = 0; f < Ease.Frames(1); f++)
            Film();

        var solver = new HumanSolver();
        var shown = new List<Step>();

        for (int k = 1; k <= StepsShown; k++)
        {
            Step? step = solver.NextStep(state);
            if (step is null)
                break;
            shown.Add(step);

            Placement placed = step.Placements[0];
            int cell = placed.Index;
            IReadOnlyList<Elimination> crossedOut = HumanSolver.Apply(state, step);
            entries[cell] = placed.Digit;

            for (int f = 0; f < StepFrames; f++)
            {
                // The panel: clear the last hint, then write this one in.
                if (f < ClearEnd)
                {
                    panel.ContentOpacity = 1 - Ease.Smooth(Ease.Span(f, 0, ClearEnd));
                }
                else
                {
                    if (f == ClearEnd)
                        panel.Show($"Step {k}", step.Technique, step.Explanation, $"Seed {seed}");
                    panel.TitleReveal = Ease.Smooth(Ease.Span(f, TitleStart, TitleEnd));
                    panel.BodyReveal = Ease.Span(f, BodyStart, BodyEnd);
                    panel.ContentOpacity = 1;
                }

                // The board: wash, ensō, then the digit.
                double fadeOut = 1 - Ease.Smooth(Ease.Span(f, FadeStart, StepFrames));
                // Several washes overlap on the cell itself, so each is lighter when there are more.
                double washIn = Ease.Smooth(Ease.Span(f, 0, WashEnd));
                double washStrength = step.Units.Count > 1 ? 0.6 : 1;
                washes.Clear();
                foreach (Unit unit in step.Units)
                    washes.Add(new UnitWash(unit, Math.Min(washIn, fadeOut) * washStrength));

                ensos.Clear();
                if (f >= EnsoStart)
                    ensos.Add(new EnsoMark(cell, Ease.Out(Ease.Span(f, EnsoStart, EnsoEnd)), fadeOut));

                double placing = f < PlaceStart ? 0 : Ease.Smooth(Ease.Span(f, PlaceStart, PlaceEnd));
                cellEffects[cell] = new CellEffect(placing);
                if (placing > 0)
                {
                    foreach (int d in shownMarks.CandidatesOf(cell))
                        markOpacity[(cell, d)] = 1 - placing;
                    foreach (Elimination e in crossedOut)
                        markOpacity[(e.Index, e.Digit)] = 1 - placing;
                }

                Film();
            }

            cellEffects.Remove(cell);
            markOpacity.Clear();
            washes.Clear();
            ensos.Clear();
            shownMarks = state.Clone();
            board.Marks = shownMarks;
        }

        Film();
        writer.Hold(Ease.Frames(2));

        return $"seed {seed}: showed {shown.Count} steps\n" +
               string.Join("\n", shown.Select((s, k) => $"        step {k + 1} [{s.Technique}]: {s.Explanation}"));
    }
}
