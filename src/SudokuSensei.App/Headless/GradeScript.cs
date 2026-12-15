using SudokuSensei.App.Views;
using SudokuSensei.Core;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films the sensei grading candidate puzzles, one after another: each appears, is solved quickly
/// with the human techniques while the panel counts what they used, and is stamped with a seal:
/// Easy, Medium or Hard by the hardest technique it needed, or a red Rejected if the sensei got
/// stuck, because a puzzle it cannot explain is thrown away.
/// </summary>
internal static class GradeScript
{
    /// <summary>Seeds 1-7 between them have every outcome: Rejected, Medium, Easy and Hard.</summary>
    public const int Candidates = 7;

    private const int AppearFrames = 14;
    private const int StrikeFrames = 8;       // an elimination step: strikes, then the marks go
    private const int StuckPause = 15;
    private const int StampFrames = 7, StampHold = 40;
    private const int ClearFrames = 10;

    public static string Run(Stage stage, FrameWriter writer, int firstSeed)
    {
        BoardView board = stage.View.Board;
        HintPanel panel = stage.View.Hints;
        var entries = new Grid();
        var strikes = new Dictionary<(int, int), double>();
        var tally = new Dictionary<string, int>();
        var verdicts = new List<string>();
        var stampTimes = new List<string>();

        void Film()
        {
            board.Entries = entries;   // changed in place; setting it marks the board for redrawing
            board.Strikes = strikes;
            writer.Write(stage.Render());
        }

        panel.Show("Sudoku Sensei", "Grading",
            "A sensei only hands out puzzles it can explain. Each candidate is solved the way a person would, " +
            "graded by the hardest step it needs, and thrown away if the sensei gets stuck.");
        board.ContentOpacity = 0;
        for (int f = 0; f < Ease.Frames(2.5); f++)
            Film();

        var solver = new HumanSolver();
        for (int k = 0; k < Candidates; k++)
        {
            int seed = firstSeed + k;
            GeneratedPuzzle candidate = Generator.Generate(seed);

            Grid state = candidate.Puzzle.Clone();
            state.FillCandidates();
            entries = new Grid();
            tally.Clear();
            board.Puzzle = candidate.Puzzle;
            board.Marks = state.Clone();
            board.Seal = null;
            strikes.Clear();

            string label = $"Candidate {k + 1} of {Candidates}";
            void Report(string title) =>
                panel.Show(label, title, Tally(candidate, tally), $"Seed {seed}");

            // The candidate appears.
            Report("Solving…");
            for (int f = 0; f < AppearFrames; f++)
            {
                board.ContentOpacity = Ease.Smooth(Ease.Span(f, 0, AppearFrames));
                Film();
            }

            // A fast solve: a placement takes one frame; an elimination shows its strikes briefly.
            var hardest = Difficulty.Easy;
            while (state.FilledCount < Grid.CellCount && solver.NextStepAndTechnique(state) is { } found)
            {
                (Step step, ITechnique technique) = found;
                if (technique.Difficulty > hardest)
                    hardest = technique.Difficulty;
                tally[step.Technique] = tally.GetValueOrDefault(step.Technique) + 1;

                if (step.Placements.Count == 0)
                {
                    foreach (Elimination e in step.Eliminations)
                        strikes[(e.Index, e.Digit)] = 0;
                    for (int f = 0; f < StrikeFrames; f++)
                    {
                        foreach (Elimination e in step.Eliminations)
                            strikes[(e.Index, e.Digit)] = Ease.Out(Ease.Span(f, 0, StrikeFrames - 3));
                        Report(step.Technique);
                        Film();
                    }
                    strikes.Clear();
                }

                HumanSolver.Apply(state, step);
                foreach (Placement p in step.Placements)
                    entries[p.Index] = p.Digit;
                board.Marks = state.Clone();
                Report(step.Technique);
                Film();
            }

            // The verdict.
            bool solved = state.FilledCount == Grid.CellCount;
            int steps = tally.Values.Sum();
            string verdict, sealText;
            if (!solved)
            {
                for (int f = 0; f < StuckPause; f++)
                    Film();
                sealText = "Rejected";
                verdict = $"The sensei got stuck after {steps} steps with {Grid.CellCount - state.FilledCount} cells still empty. " +
                          "A puzzle it cannot explain is thrown away.";
            }
            else
            {
                sealText = hardest.ToString();
                verdict = hardest switch
                {
                    Difficulty.Easy => $"Singles alone solve it, in {steps} steps.",
                    Difficulty.Medium => $"It needs a naked pair. Solved in {steps} steps.",
                    _ => $"It needs a pointing pair. Solved in {steps} steps.",
                };
            }
            verdicts.Add(sealText);
            stampTimes.Add($"{sealText} at {writer.Seconds:0.0} s (frame {writer.Count})");

            panel.Show(label, sealText, verdict, $"Seed {seed}");
            for (int f = 0; f < StampFrames + StampHold; f++)
            {
                board.Seal = new SealMark(sealText, !solved, Ease.Out(Ease.Span(f, 0, StampFrames)));
                Film();
            }

            // Clear the sheet for the next candidate.
            for (int f = 0; f < ClearFrames; f++)
            {
                board.ContentOpacity = 1 - Ease.Smooth(Ease.Span(f, 0, ClearFrames));
                Film();
            }
        }

        // The tally of the whole session.
        var counts = verdicts.GroupBy(v => v).ToDictionary(g => g.Key, g => g.Count());
        string Count(string key) => counts.GetValueOrDefault(key).ToString();
        string summary = $"Of {Candidates} candidates: {Count("Easy")} Easy, {Count("Medium")} Medium, {Count("Hard")} Hard, " +
                         $"and {Count("Rejected")} thrown away. Only the puzzles the sensei can explain are handed out.";
        panel.Show("Sudoku Sensei", "Graded", summary);
        for (int f = 0; f < Ease.Frames(1); f++)
            Film();
        writer.Hold(Ease.Frames(2));

        return $"seeds {firstSeed}-{firstSeed + Candidates - 1}: {string.Join(", ", verdicts)}\n" +
               $"        stamps: {string.Join("; ", stampTimes)}";
    }

    /// <summary>"27 clues\nNaked single: 12\nHidden single: 4" - what the solve has used so far.</summary>
    private static string Tally(GeneratedPuzzle candidate, IReadOnlyDictionary<string, int> tally)
    {
        var lines = new List<string> { $"{candidate.Puzzle.FilledCount} clues" };
        foreach (string technique in new[] { "Naked single", "Hidden single", "Naked pair", "Pointing pair", "Pointing triple" })
            if (tally.TryGetValue(technique, out int n))
                lines.Add($"{technique}s: {n}");
        return string.Join("\n", lines);
    }
}
