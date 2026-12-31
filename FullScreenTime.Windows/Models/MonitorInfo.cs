namespace FullScreenTime.Windows.Models;

/// <summary>
/// Describes a connected Windows display monitor in physical device pixels.
/// </summary>
public sealed record MonitorInfo(
    string DeviceName,
    string DisplayLabel,
    bool IsPrimary,
    int PixelLeft,
    int PixelTop,
    int PixelWidth,
    int PixelHeight,
    int WorkPixelLeft,
    int WorkPixelTop,
    int WorkPixelWidth,
    int WorkPixelHeight)
{
    public override string ToString() => DisplayLabel;
}
