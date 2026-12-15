using System.Windows;
using System.Windows.Input;
using SudokuSensei.App.Game;
using SudokuSensei.Core.Human;

namespace SudokuSensei.App;

public partial class MainWindow : Window
{
    private readonly GameController _game;

    public MainWindow()
    {
        InitializeComponent();
        _game = new GameController(View, new Random());
        _game.NewPuzzle(Difficulty.Easy);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_game.HandleKey(e.Key))
            e.Handled = true;
    }
}
