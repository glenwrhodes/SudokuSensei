using System.Windows;
using System.Windows.Input;
using SudokuSensei.App.Views;
using SudokuSensei.Core;
using SudokuSensei.Core.Game;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App.Game;

/// <summary>
/// Plays a game on the main view: the New and Hint buttons, clicks on the board and typed keys
/// all come here, and every change is drawn by <see cref="Render"/>. The play script drives the
/// same methods, so what it films is what a person gets.
/// </summary>
public sealed class GameController
{
    private readonly MainView _view;
    private readonly Random _rng;
    private GameSession? _game;
    private int? _selected;
    private bool _generating;

    // What the panel says right now.
    private string _label = "Sudoku Sensei", _title = "Welcome", _body = "", _footer = "";

    public GameController(MainView view, Random rng)
    {
        _view = view;
        _rng = rng;

        HintPanel panel = view.Hints;
        panel.ShowControls = true;
        panel.NewPuzzleRequested += NewPuzzle;
        panel.HintRequested += PressHint;
        view.Board.MouseLeftButtonDown += (_, e) => HandleBoardClick(e.GetPosition(view.Board));

        _body = "Choose a puzzle: Easy needs only singles, Medium a naked pair, Hard a pointing pair. " +
                "Click a cell and type a digit, or press Hint whenever you want the next step.";
        _view.Board.Puzzle = new Grid();
        Render();
    }

    /// <summary>Generate new puzzles off the UI thread (the window) or right away (scripts).</summary>
    public bool GenerateInBackground { get; set; } = true;

    public GameSession? Session => _game;

    // ---- Input -------------------------------------------------------------------------------

    public async void NewPuzzle(Difficulty difficulty)
    {
        if (_generating)
            return;

        int seed = _rng.Next(1, 1_000_000);
        GradedPuzzle graded;
        if (GenerateInBackground)
        {
            _generating = true;
            Say("Sudoku Sensei", "Preparing…", $"Grinding fresh ink for a {difficulty.ToString().ToLowerInvariant()} puzzle.", "");
            Render();
            try
            {
                graded = await Task.Run(() => Generator.GenerateExplainable(seed, difficulty));
            }
            finally
            {
                _generating = false;
            }
        }
        else
        {
            graded = Generator.GenerateExplainable(seed, difficulty);
        }

        _game = GameSession.From(graded);
        _selected = null;
        string needs = difficulty switch
        {
            Difficulty.Easy => "Singles alone will solve it.",
            Difficulty.Medium => "Somewhere it needs a naked pair.",
            _ => "Somewhere it needs a pointing pair.",
        };
        Say($"A new {difficulty.ToString().ToLowerInvariant()} puzzle", difficulty.ToString(),
            $"{graded.Generated.Puzzle.FilledCount} clues and one solution. {needs} Click a cell and type a digit, or press Hint.",
            "");
        Render();
    }

    public void HandleBoardClick(Point pointOnBoard)
    {
        if (_game is null)
            return;
        _selected = _view.Board.CellAt(pointOnBoard);
        Render();
    }

    /// <summary>Digits type into the selected cell, 0 / Delete / Backspace erase, arrows move. Returns true if used.</summary>
    public bool HandleKey(Key key)
    {
        if (_game is null)
            return false;

        int? digit = key switch
        {
            >= Key.D0 and <= Key.D9 => key - Key.D0,
            >= Key.NumPad0 and <= Key.NumPad9 => key - Key.NumPad0,
            Key.Delete or Key.Back => 0,
            _ => null,
        };
        if (digit is int d)
        {
            if (_selected is int cell)
                Enter(cell, d);
            return true;
        }

        (int dr, int dc) = key switch
        {
            Key.Up => (-1, 0),
            Key.Down => (1, 0),
            Key.Left => (0, -1),
            Key.Right => (0, 1),
            _ => (0, 0),
        };
        if (dr == 0 && dc == 0)
            return false;

        int current = _selected ?? 40;
        int row = Math.Clamp(Grid.RowOf(current) + dr, 0, 8), column = Math.Clamp(Grid.ColumnOf(current) + dc, 0, 8);
        _selected = Grid.IndexOf(row, column);
        Render();
        return true;
    }

    private void Enter(int cell, int digit)
    {
        bool hadHint = _game!.Pending is not null;
        if (!_game.Enter(cell, digit))
            return;

        if (_game.IsSolved)
            Say("Sudoku Sensei", "Solved", "Every cell is filled and every digit is right. Well done.", "");
        else if (hadHint)
            _footer = "The board changed, so that hint was put aside. Press Hint for a fresh look.";
        Render();
    }

    public void PressHint()
    {
        if (_game is null || _generating)
            return;

        (Hint hint, bool applied) = _game.PressHint();
        if (applied)
        {
            _footer = hint.Kind == HintKind.Mistake
                ? "Erased. Press Hint for the next step."
                : "Done. Press Hint for the next step.";
            if (_game.IsSolved)
                Say("Sudoku Sensei", "Solved", "Every cell is filled and every digit is right. Well done.", "");
        }
        else
        {
            string footer = hint.Kind switch
            {
                HintKind.Mistake => "Press Hint again to erase it.",
                HintKind.Step when hint.Step!.Placements.Count > 0 => "Press Hint again to fill it in.",
                HintKind.Step when hint.Step!.Eliminations.Count == 1 => "Press Hint again to cross it out.",
                HintKind.Step => "Press Hint again to cross them out.",
                _ => "",
            };
            Say("The sensei says", hint.Title, hint.Explanation, footer);
        }
        Render();
    }

    // ---- Drawing -----------------------------------------------------------------------------

    private void Say(string label, string title, string body, string footer) =>
        (_label, _title, _body, _footer) = (label, title, body, footer);

    /// <summary>Draws the session onto the board and the panel.</summary>
    public void Render()
    {
        BoardView board = _view.Board;
        _view.Hints.Show(_label, _title, _body, _footer);
        foreach (var button in new[] { _view.Hints.NewEasy, _view.Hints.NewMedium, _view.Hints.NewHard, _view.Hints.Hint })
            button.IsEnabled = !_generating;

        if (_game is null)
            return;

        board.Puzzle = _game.Puzzle;
        board.Entries = _game.Entries;
        board.Marks = _game.Board();
        board.SelectedCell = _selected;

        // Red ink for digits that clash, or that the sensei has pointed out.
        var effects = new Dictionary<int, CellEffect>();
        for (int i = 0; i < Grid.CellCount; i++)
            if (_game.ShowsAsWrong(i))
                effects[i] = new CellEffect(1, 1);
        board.Effects = effects;

        // The waiting hint, if any: where it looks, what it rests on, what it crosses out.
        var washes = new List<UnitWash>();
        var ensos = new List<EnsoMark>();
        var glows = new Dictionary<int, double>();
        var strikes = new Dictionary<(int, int), double>();
        if (_game.Pending is { } hint)
        {
            if (hint.Kind == HintKind.Mistake)
            {
                ensos.Add(new EnsoMark(hint.Cell!.Value));
            }
            else if (hint.Step is { } step)
            {
                double strength = step.Units.Count > 1 ? 0.6 : 1;
                washes.AddRange(step.Units.Select(u => new UnitWash(u, strength)));
                if (step.Placements.Count > 0)
                    ensos.AddRange(step.Placements.Select(p => new EnsoMark(p.Index)));
                else
                    foreach (int c in step.Cells)
                        glows[c] = 1;
                foreach (Elimination e in step.Eliminations)
                    strikes[(e.Index, e.Digit)] = 1;
            }
        }
        board.Washes = washes;
        board.Ensos = ensos;
        board.CellGlows = glows;
        board.Strikes = strikes;
    }
}
