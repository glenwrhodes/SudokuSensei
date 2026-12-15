using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using SudokuSensei.App.Game;
using SudokuSensei.App.Views;
using SudokuSensei.Core.Game;
using SudokuSensei.Core.Human;
using Grid = SudokuSensei.Core.Grid;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Films the app being played the way a person would, with scripted input through the real
/// controls: press New Hard, type two right digits and one wrong one, then press Hint. The sensei
/// catches the mistake first, erases it, and then hint by hint works up to the pointing pair.
/// A drawn pointer shows where each click lands.
/// </summary>
internal static class PlayScript
{
    /// <summary>
    /// Seeds the game's random numbers. Found by searching: with it, the first New Hard puzzle has
    /// 25 clues and its pointing pair is the fifth step, so the clip reaches it quickly.
    /// </summary>
    public const int RandomSeed = 16;

    public static string Run(Stage stage, FrameWriter writer)
    {
        MainView view = stage.View;
        var game = new GameController(view, new Random(RandomSeed)) { GenerateInBackground = false };
        BoardView board = view.Board;
        HintPanel panel = view.Hints;
        var log = new List<string>();

        Point pointer = new(1650, 1000);

        void Film(int frames = 1)
        {
            for (int f = 0; f < frames; f++)
                writer.Write(stage.Render());
        }

        Point Centre(FrameworkElement e)
        {
            view.UpdateLayout();
            return e.TranslatePoint(new Point(e.ActualWidth / 2, e.ActualHeight / 2), view);
        }

        Point CellOnScreen(int index)
        {
            view.UpdateLayout();
            return board.TranslatePoint(board.CellCentre(index), view);
        }

        void MoveTo(Point target, int frames)
        {
            Point from = pointer;
            for (int f = 0; f < frames; f++)
            {
                double t = Ease.Smooth((f + 1) / (double)frames);
                pointer = from + (target - from) * t;
                view.SetPointer(pointer);
                Film();
            }
        }

        // A click: the ring spreads from the pointer, and the action happens as it starts.
        void Click(Action action)
        {
            for (int f = 0; f < 10; f++)
            {
                if (f == 1)
                    action();
                view.SetPointer(pointer, (f + 1) / 10.0);
                Film();
            }
            view.SetPointer(pointer);
        }

        void PressButton(Button button, int travel = 18)
        {
            MoveTo(Centre(button) + new Vector(4, 6), travel);
            Click(() => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button)));
        }

        void ClickCell(int index)
        {
            MoveTo(CellOnScreen(index) + new Vector(6, 8), 16);
            Click(() => game.HandleBoardClick(board.CellCentre(index)));
        }

        void Type(int digit)
        {
            game.HandleKey(Key.D0 + digit);
            Film();
        }

        // Brush in what the app just showed: the panel's text, the ensō and any red strikes.
        void Reveal(int frames)
        {
            var ensos = board.Ensos?.ToList() ?? new List<EnsoMark>();
            var strikes = board.Strikes?.Keys.OrderBy(k => k.Item1).ThenBy(k => k.Item2).ToList() ?? new();
            for (int f = 0; f < frames; f++)
            {
                double p = (f + 1) / (double)frames;
                panel.TitleReveal = Ease.Smooth(Math.Min(1, p * 3));
                panel.BodyReveal = Math.Clamp((p - 0.15) / 0.85, 0, 1);
                board.Ensos = ensos.Select(e => e with { Progress = Ease.Out(Math.Min(1, p * 2.5)) }).ToList();
                board.Strikes = strikes
                    .Select((k, i) => (k, v: Ease.Out(Math.Clamp(p * 1.6 - i * 0.12, 0, 1))))
                    .ToDictionary(x => x.k, x => x.v);
                Film();
            }
        }

        // ---- The app at rest, then New Hard ---------------------------------------------------
        view.SetPointer(pointer);
        Film(Ease.Frames(1.5));
        PressButton(panel.NewHard, 30);
        GameSession session = game.Session!;
        log.Add($"New Hard: {session.Puzzle.FilledCount} clues, {session.Puzzle}");
        Reveal(30);
        Film(Ease.Frames(2));

        // ---- Two right digits and one wrong one ------------------------------------------------
        // The right ones are what a person would spot first: the first two steps of a human solve.
        IReadOnlyList<Step> plan = new HumanSolver().Solve(session.Puzzle).Steps;
        var right = plan.SelectMany(s => s.Placements).Take(2).ToList();
        foreach (Placement p in right)
        {
            ClickCell(p.Index);
            Film(6);
            Type(p.Digit);
            Film(18);
            log.Add($"typed {p.Digit} in {Grid.NameOf(p.Index)} (right)");
        }

        // The wrong one is a plausible slip: a digit still pencilled in that cell, but not its answer,
        // in a cell the solve only reaches late, so nothing about it looks wrong yet.
        (int cell, int digit) mistake = plan.SelectMany(s => s.Placements).Reverse()
            .Select(p => (p.Index, Wrong: session.Board().CandidatesOf(p.Index).FirstOrDefault(d => d != p.Digit)))
            .First(x => x.Wrong != 0);
        ClickCell(mistake.cell);
        Film(6);
        Type(mistake.digit);
        log.Add($"typed {mistake.digit} in {Grid.NameOf(mistake.cell)} (wrong; the answer is {session.Solution[mistake.cell]})");
        Film(Ease.Frames(1.2));

        // ---- Hint: the sensei catches the mistake, then erases it --------------------------------
        PressButton(panel.Hint, 26);
        log.Add($"Hint: {session.Pending?.Title}");
        Reveal(36);
        Film(Ease.Frames(3.3));
        PressButton(panel.Hint, 6);
        Film(Ease.Frames(1.3));

        // ---- Hint after hint, up to the pointing pair ------------------------------------------------
        for (int presses = 0; presses < 30; presses++)
        {
            PressButton(panel.Hint, 6);
            Step? step = session.Pending?.Step;
            if (step is null)
                break;
            bool pointing = step.Technique.StartsWith("Pointing");
            log.Add($"Hint: {step.Technique}");

            Reveal(pointing ? 70 : 30);
            Film(Ease.Frames(pointing ? 6.5 : 2.2));
            PressButton(panel.Hint, 6);
            Film(Ease.Frames(pointing ? 2.5 : 0.9));
            if (pointing)
                break;
        }

        // ---- Rest ------------------------------------------------------------------------------------------
        MoveTo(new Point(1650, 1000), 20);
        view.SetPointer(null);
        Film(Ease.Frames(1));
        writer.Hold(Ease.Frames(1.5));

        return string.Join("\n        ", log);
    }
}
