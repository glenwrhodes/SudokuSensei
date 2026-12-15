using System.Windows;
using SudokuSensei.App.Headless;

namespace SudokuSensei.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var options = LaunchOptions.Parse(e.Args);

        if (options.Error is not null)
        {
            HeadlessConsole.Attach();
            Console.Error.WriteLine(options.Error);
            Console.Error.WriteLine(LaunchOptions.Usage);
            Shutdown(2);
            return;
        }

        if (options.Mode != LaunchMode.Window)
        {
            // Headless: no Window is ever created. Render offscreen, report, exit.
            HeadlessConsole.Attach();
            Shutdown(HeadlessRunner.Run(options));
            return;
        }

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
