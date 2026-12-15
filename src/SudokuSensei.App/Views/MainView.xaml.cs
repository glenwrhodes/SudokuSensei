using System.Windows.Controls;

namespace SudokuSensei.App.Views;

/// <summary>
/// Everything the player sees. Shown inside MainWindow, or rendered offscreen by the headless modes.
/// </summary>
public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }
}
