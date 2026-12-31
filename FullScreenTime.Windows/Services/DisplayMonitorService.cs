using System.Runtime.InteropServices;
using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Native;

namespace FullScreenTime.Windows.Services;

/// <summary>
/// Enumerates connected Windows displays using native Win32 monitor APIs.
/// </summary>
public sealed class DisplayMonitorService
{
    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var rawMonitors = new List<(string DeviceName, bool IsPrimary, NativeDisplayMethods.Rect Monitor, NativeDisplayMethods.Rect Work)>();

        bool Callback(IntPtr hMonitor, IntPtr hdcMonitor, ref NativeDisplayMethods.Rect lprcMonitor, IntPtr dwData)
        {
            var info = new NativeDisplayMethods.MonitorInfoEx
            {
                CbSize = Marshal.SizeOf<NativeDisplayMethods.MonitorInfoEx>(),
                SzDevice = string.Empty
            };

            if (NativeDisplayMethods.GetMonitorInfo(hMonitor, ref info))
            {
                bool isPrimary = (info.DwFlags & NativeDisplayMethods.MonitorInfoPrimary) != 0;
                rawMonitors.Add((info.SzDevice, isPrimary, info.RcMonitor, info.RcWork));
            }

            return true;
        }

        NativeDisplayMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Callback, IntPtr.Zero);

        var ordered = rawMonitors
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.Monitor.Left)
            .ThenBy(m => m.Monitor.Top)
            .ToList();

        var result = new List<MonitorInfo>(ordered.Count);
        for (int i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            string primaryTag = item.IsPrimary ? " (Primary)" : string.Empty;
            string label = $"Display {i + 1}{primaryTag} · {item.Monitor.Width}×{item.Monitor.Height}";

            result.Add(new MonitorInfo(
                DeviceName: item.DeviceName,
                DisplayLabel: label,
                IsPrimary: item.IsPrimary,
                PixelLeft: item.Monitor.Left,
                PixelTop: item.Monitor.Top,
                PixelWidth: item.Monitor.Width,
                PixelHeight: item.Monitor.Height,
                WorkPixelLeft: item.Work.Left,
                WorkPixelTop: item.Work.Top,
                WorkPixelWidth: item.Work.Width,
                WorkPixelHeight: item.Work.Height));
        }

        return result;
    }

    public static MonitorInfo? ResolveMonitor(IReadOnlyList<MonitorInfo> monitors, string? preferredDeviceName)
    {
        if (monitors.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(preferredDeviceName))
        {
            var match = monitors.FirstOrDefault(m =>
                string.Equals(m.DeviceName, preferredDeviceName, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        return monitors.FirstOrDefault(m => m.IsPrimary) ?? monitors[0];
    }
}
