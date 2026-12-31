namespace FullScreenTime.Windows.Models;

public enum AcLineState
{
    Offline,
    Online,
    Unknown
}

public enum BatteryVisualState
{
    Normal,
    Charging,
    PluggedIn,
    Low,
    Critical,
    NoBattery,
    Unknown
}

/// <summary>
/// Parsed representation of the real Windows system power and battery state.
/// </summary>
public sealed record BatteryStatus(
    int? Percentage,
    double FillRatio,
    bool IsCharging,
    AcLineState AcLineState,
    bool HasBattery,
    BatteryVisualState VisualState,
    string DisplayText,
    string? AlertBadgeText,
    string TooltipText,
    string AccessibleDescription)
{
    public bool IsPluggedInNotCharging => HasBattery && !IsCharging && AcLineState == AcLineState.Online;

    public bool IsUnavailableOrMissing => VisualState is BatteryVisualState.NoBattery or BatteryVisualState.Unknown;

    public static BatteryStatus CreateUnavailable() => new(
        Percentage: null,
        FillRatio: 0.0,
        IsCharging: false,
        AcLineState: AcLineState.Unknown,
        HasBattery: false,
        VisualState: BatteryVisualState.Unknown,
        DisplayText: "N/A",
        AlertBadgeText: null,
        TooltipText: "Battery status unavailable",
        AccessibleDescription: "Battery status unavailable");
}
