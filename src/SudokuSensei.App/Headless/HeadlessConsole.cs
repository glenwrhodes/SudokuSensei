using System.Runtime.InteropServices;

namespace SudokuSensei.App.Headless;

/// <summary>
/// This is a WinExe, so it has no console of its own. In headless modes, borrow the parent's
/// console (if any) so messages show up in the terminal that launched us.
/// </summary>
internal static class HeadlessConsole
{
    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachConsole(int processId);

    public static void Attach()
    {
        // Already redirected to a pipe or file: keep that.
        if (Console.IsOutputRedirected)
            return;
        AttachConsole(AttachParentProcess);
    }
}
