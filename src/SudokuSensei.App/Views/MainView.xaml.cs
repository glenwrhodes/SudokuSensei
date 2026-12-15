using System.Windows.Controls;
using SudokuGrid = SudokuSensei.Core.Grid;

namespace SudokuSensei.App.Views;

/// <summary>
/// Everything the player sees. Shown inside MainWindow, or rendered offscreen by the headless modes.
/// </summary>
public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        Board.Puzzle = SudokuGrid.Parse(SamplePuzzles.Classic);
    }
}
