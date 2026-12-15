using SudokuSensei.App.Views;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films what happens when the singles run out. The solver races through every naked and hidden
/// single, stops at the dead end, says so, then plays the first harder step slowly: the unit
/// washed, the cells it rests on lit, its explanation written in the panel, and the marks it
/// removes struck through in red before they fade. If no technique the sensei knows can move,
/// it says that instead.
/// </summary>
internal static class StuckScript
{
    private const int RaceFrames = 7;   // per single while racing

    // The harder step, frame by frame (9 seconds):
    private const int StepFrames = 270;
    private const int ClearEnd = 8, TitleStart = 8, TitleEnd = 22;
    private const int BodyStart = 22, BodyEnd = 100;
    private const int WashEnd = 16, GlowStart = 10, GlowEnd = 28;
    private const int StrikeStart = 104, StrikeEvery = 8, StrikeLength = 10;
    private const int GoneStart = 200, GoneEnd = 222;   // struck marks fade away
    private const int LightsOutStart = 226, LightsOutEnd = 254;

    public static string Run(Stage stage, FrameWriter writer, int seed)
    {
        GeneratedPuzzle generated = Generator.Generate(seed);
        BoardView board = stage.View.Board;
        HintPanel panel = stage.View.Hints;

        Grid state = generated.Puzzle.Clone();
        state.FillCandidates();
        Grid shownMarks = state.Clone();
        var entries = new Grid();
        var cellEffects = new Dictionary<int, CellEffect>();
        var markOpacity = new Dictionary<(int, int), double>();
        var strikes = new Dictionary<(int, int), double>();
        var glows = new Dictionary<int, double>();
        var ensos = new List<EnsoMark>();
        var washes = new List<UnitWash>();

        board.Puzzle = generated.Puzzle;
        board.Entries = entries;
        board.Marks = shownMarks;

        void Film()
        {
            // Same objects, changed in place; setting them marks the board for redrawing.
            board.Entries = entries;
            board.Effects = cellEffects;
            board.MarkOpacity = markOpacity;
            board.Strikes = strikes;
            board.CellGlows = glows;
            board.Ensos = ensos;
            board.Washes = washes;
            writer.Write(stage.Render());
        }

        void Hold(int frames)
        {
            for (int f = 0; f < frames; f++)
                Film();
        }

        // Write a panel message in over a number of frames, then hold it.
        void Say(string label, string title, string body, int writeFrames, int holdFrames)
        {
            int clear = 8;
            for (int f = 0; f < clear; f++)
            {
                panel.ContentOpacity = 1 - Ease.Smooth(Ease.Span(f, 0, clear));
                Film();
            }
            panel.Show(label, title, body, $"Seed {seed}");
            for (int f = 0; f < writeFrames; f++)
            {
                panel.TitleReveal = Ease.Smooth(Ease.Span(f, 0, 12));
                panel.BodyReveal = Ease.Span(f, 8, writeFrames);
                Film();
            }
            Hold(holdFrames);
        }

        // ---- 1. The puzzle, and the plan --------------------------------------------------
        panel.Show("Sudoku Sensei", "Singles first",
            "The sensei fills in every single it can see, as quickly as a practised hand.", $"Seed {seed}");
        Hold(Ease.Frames(2.5));

        // ---- 2. The race through the singles ------------------------------------------------
        var singles = new HumanSolver(new ITechnique[] { new NakedSingle(), new HiddenSingle() });
        int raced = 0;
        while (singles.NextStep(state) is { } step)
        {
            raced++;
            Placement placed = step.Placements[0];
            IReadOnlyList<Elimination> crossedOut = HumanSolver.Apply(state, step);
            entries[placed.Index] = placed.Digit;
            panel.Show($"Step {raced}", step.Technique, $"{placed.Digit} in {Grid.NameOf(placed.Index)}.", $"Seed {seed}");

            for (int f = 0; f < RaceFrames; f++)
            {
                double p = Ease.Smooth(Ease.Span(f, 0, RaceFrames - 2));
                ensos.Clear();
                ensos.Add(new EnsoMark(placed.Index, 1, 1 - Ease.Smooth(Ease.Span(f, 3, RaceFrames))));
                cellEffects[placed.Index] = new CellEffect(p);
                foreach (int d in shownMarks.CandidatesOf(placed.Index))
                    markOpacity[(placed.Index, d)] = 1 - p;
                foreach (Elimination e in crossedOut)
                    markOpacity[(e.Index, e.Digit)] = 1 - p;
                Film();
            }

            cellEffects.Remove(placed.Index);
            markOpacity.Clear();
            ensos.Clear();
            shownMarks = state.Clone();
            board.Marks = shownMarks;
        }

        // ---- 3. The dead end -------------------------------------------------------------------
        Hold(Ease.Frames(0.7));
        int empty = Grid.CellCount - state.FilledCount;
        if (empty == 0)
        {
            Say("Solved", "No dead end", $"Singles alone solved this puzzle in {raced} steps.", 40, Ease.Frames(3));
            return $"seed {seed}: singles solved it in {raced} steps; nothing to show";
        }

        Say($"After {raced} steps", "Stuck",
            $"{empty} cells are still empty, but no cell is down to one mark, and no digit has only one place left " +
            "in any row, column or box. The singles have run out.",
            60, Ease.Frames(2.2));

        Step? harder = new HumanSolver().NextStep(state);
        if (harder is null)
        {
            Say("Beyond the sensei", "No next step",
                "None of the sensei's techniques can move from here. A person would need deeper reasoning, " +
                "such as following chains of pairs across the grid.",
                70, Ease.Frames(3.5));
            writer.Hold(Ease.Frames(1));
            return $"seed {seed}: singles stall after {raced} steps with {empty} cells empty; no known technique applies";
        }

        // ---- 4. The harder step, slowly ------------------------------------------------------------
        IReadOnlyList<Elimination> removed = HumanSolver.Apply(state, harder);
        var order = removed.OrderBy(e => e.Index).ThenBy(e => e.Digit).ToList();

        for (int f = 0; f < StepFrames; f++)
        {
            if (f < ClearEnd)
            {
                panel.ContentOpacity = 1 - Ease.Smooth(Ease.Span(f, 0, ClearEnd));
            }
            else
            {
                if (f == ClearEnd)
                    panel.Show($"Step {raced + 1}", harder.Technique, harder.Explanation, $"Seed {seed}");
                panel.TitleReveal = Ease.Smooth(Ease.Span(f, TitleStart, TitleEnd));
                panel.BodyReveal = Ease.Span(f, BodyStart, BodyEnd);
                panel.ContentOpacity = 1;
            }

            double lightsOut = 1 - Ease.Smooth(Ease.Span(f, LightsOutStart, LightsOutEnd));
            washes.Clear();
            double washStrength = harder.Units.Count > 1 ? 0.7 : 1;
            foreach (Unit unit in harder.Units)
                washes.Add(new UnitWash(unit, Math.Min(Ease.Smooth(Ease.Span(f, 0, WashEnd)), lightsOut) * washStrength));

            double glow = f < GlowStart ? 0 : Math.Min(Ease.Smooth(Ease.Span(f, GlowStart, GlowEnd)), lightsOut);
            foreach (int c in harder.Cells)
                glows[c] = glow;

            // Red strokes cross out the marks one after another, then the struck marks fade.
            double gone = f < GoneStart ? 0 : Ease.Smooth(Ease.Span(f, GoneStart, GoneEnd));
            for (int k = 0; k < order.Count; k++)
            {
                int start = StrikeStart + k * StrikeEvery;
                if (f < start)
                    continue;
                var key = (order[k].Index, order[k].Digit);
                strikes[key] = Ease.Out(Ease.Span(f, start, start + StrikeLength));
                markOpacity[key] = 1 - gone;
            }

            Film();
        }

        strikes.Clear();
        markOpacity.Clear();
        glows.Clear();
        washes.Clear();
        shownMarks = state.Clone();
        board.Marks = shownMarks;
        Film();
        writer.Hold(Ease.Frames(2));

        return $"seed {seed}: {raced} singles, stuck with {empty} cells empty, then step {raced + 1}:\n" +
               $"        [{harder.Technique}] {harder.Explanation}";
    }
}
