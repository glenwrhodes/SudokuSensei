using System.Windows;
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

    /// <summary>
    /// Shows the scripted pointer with its tip at <paramref name="tip"/> (in this view's
    /// coordinates), or hides it when null. <paramref name="click"/> runs 0 to 1 through a click:
    /// a vermilion ring spreads from the tip and fades.
    /// </summary>
    public void SetPointer(Point? tip, double click = 0)
    {
        if (tip is not Point p)
        {
            PointerLayer.Visibility = Visibility.Collapsed;
            return;
        }

        PointerLayer.Visibility = Visibility.Visible;
        Canvas.SetLeft(PointerArrow, p.X);
        Canvas.SetTop(PointerArrow, p.Y);

        double radius = 6 + 26 * click;
        ClickRipple.Width = ClickRipple.Height = radius * 2;
        Canvas.SetLeft(ClickRipple, p.X - radius);
        Canvas.SetTop(ClickRipple, p.Y - radius);
        ClickRipple.Opacity = click is > 0 and < 1 ? 1 - click : 0;
    }
}
