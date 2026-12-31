using System.Runtime.InteropServices;

namespace FullScreenTime.Windows.Native;

internal static class NativePowerMethods
{
    internal const int WmPowerBroadcast = 0x0218;
    internal const int WmTimeChange = 0x001E;
    internal const int WmDisplayChange = 0x007E;

    internal const int PbtApmPowerStatusChange = 0x000A;
    internal const int PbtApmResumeSuspend = 0x0007;
    internal const int PbtApmResumeAutomatic = 0x0012;

    /// <summary>
    /// Native Win32 SYSTEM_POWER_STATUS structure (12 bytes).
    /// Reference: https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-system_power_status
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }

    [Flags]
    internal enum ExecutionState : uint
    {
        SystemRequired = 0x00000001,
        DisplayRequired = 0x00000002,
        Continuous = 0x80000000
    }

    /// <summary>
    /// Retrieves the power status of the system from Kernel32.dll.
    /// Reference: https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getsystempowerstatus
    /// </summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetSystemPowerStatus(out SystemPowerStatus lpSystemPowerStatus);

    /// <summary>
    /// Informs Windows that the application is in use to prevent display or system idle sleep.
    /// </summary>
    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern ExecutionState SetThreadExecutionState(ExecutionState esFlags);
}
