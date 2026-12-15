using System.Runtime.InteropServices;

namespace SudokuSensei.App.Headless;

/// <summary>
/// Windows 11 moves a process with no foreground window onto power-saving CPU settings
/// ("EcoQoS") a few seconds after it starts. For a headless render that made every frame about
/// four times slower. A render job is work the user asked for, so opt out while it runs.
/// </summary>
internal static class PowerThrottling
{
    private const int ProcessPowerThrottling = 4;          // PROCESS_INFORMATION_CLASS
    private const uint ExecutionSpeed = 0x1;               // PROCESS_POWER_THROTTLING_EXECUTION_SPEED

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessInformation(IntPtr process, int infoClass, ref PowerThrottlingState info, int size);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    /// <summary>Asks Windows to run this process at full speed. Harmless if it is not supported.</summary>
    public static void OptOut()
    {
        // Controlling the execution-speed flag with its state bit cleared means "never throttle".
        var state = new PowerThrottlingState { Version = 1, ControlMask = ExecutionSpeed, StateMask = 0 };
        SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, ref state, Marshal.SizeOf<PowerThrottlingState>());
    }
}
