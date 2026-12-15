using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace SudokuSensei.App.Views;

/// <summary>
/// The sensei's sheet beside the board: a small label, the technique's name in ink with a brushed
/// rule, and the explanation. Text can be revealed gradually, as if being written.
/// </summary>
public partial class HintPanel : UserControl
{
    private string _body = "";

    public HintPanel()
    {
        InitializeComponent();
        Show("Sudoku Sensei", "Hints",
            "Ask for a hint and the sensei shows the next step a person would take, and why.");
    }

    /// <summary>Replaces the panel's text, fully shown. Use the reveal properties to write it in.</summary>
    public void Show(string label, string title, string body, string footer = "")
    {
        LabelText.Text = label;
        TitleText.Text = title;
        FooterText.Text = footer;
        _body = body;
        TitleReveal = 1;
        BodyReveal = 1;
        ContentOpacity = 1;
    }

    /// <summary>0 to 1: fades the title in and brushes its rule.</summary>
    public double TitleReveal
    {
        set
        {
            TitleText.Opacity = value;
            Rule.Progress = value;
        }
    }

    /// <summary>
    /// 0 to 1: how much of the explanation has been written. The unwritten rest is laid out but
    /// invisible, so the lines never reflow as the text appears.
    /// </summary>
    public double BodyReveal
    {
        set
        {
            int shown = (int)Math.Round(Math.Clamp(value, 0, 1) * _body.Length);
            BodyText.Inlines.Clear();
            BodyText.Inlines.Add(new Run(_body[..shown]));
            if (shown < _body.Length)
                BodyText.Inlines.Add(new Run(_body[shown..]) { Foreground = Brushes.Transparent });
        }
    }

    /// <summary>Fades all the text together, for clearing the sheet between hints.</summary>
    public double ContentOpacity
    {
        set => TextArea.Opacity = value;
    }

    // ---- The game's buttons ------------------------------------------------------------------

    /// <summary>Shows the New Easy / New Medium / New Hard and Hint buttons.</summary>
    public bool ShowControls
    {
        set => Controls.Visibility = value ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    public event Action<Core.Human.Difficulty>? NewPuzzleRequested;
    public event Action? HintRequested;

    public Button NewEasy => NewEasyButton;
    public Button NewMedium => NewMediumButton;
    public Button NewHard => NewHardButton;
    public Button Hint => HintButton;

    private void OnNewEasy(object sender, System.Windows.RoutedEventArgs e) => NewPuzzleRequested?.Invoke(Core.Human.Difficulty.Easy);
    private void OnNewMedium(object sender, System.Windows.RoutedEventArgs e) => NewPuzzleRequested?.Invoke(Core.Human.Difficulty.Medium);
    private void OnNewHard(object sender, System.Windows.RoutedEventArgs e) => NewPuzzleRequested?.Invoke(Core.Human.Difficulty.Hard);
    private void OnHint(object sender, System.Windows.RoutedEventArgs e) => HintRequested?.Invoke();
}
