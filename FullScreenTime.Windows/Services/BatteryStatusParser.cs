using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Services;

/// <summary>
/// Pure, deterministic interpreter for Windows SYSTEM_POWER_STATUS readings.
/// </summary>
public static class BatteryStatusParser
{
    public const byte AcOffline = 0;
    public const byte AcOnline = 1;
    public const byte AcUnknown = 255;

    public const byte FlagHigh = 1;
    public const byte FlagLow = 2;
    public const byte FlagCritical = 4;
    public const byte FlagCharging = 8;
    public const byte FlagNoSystemBattery = 128;
    public const byte FlagUnknown = 255;

    public const byte PercentUnknown = 255;

    public const int LowBatteryThresholdPercent = 15;
    public const int CriticalBatteryThresholdPercent = 5;

    public static BatteryStatus Parse(RawPowerStatus raw)
    {
        var acState = raw.AcLineStatus switch
        {
            AcOffline => AcLineState.Offline,
            AcOnline => AcLineState.Online,
            _ => AcLineState.Unknown
        };

        // Check FlagUnknown (255 / 0xFF) first because 0xFF has all flag bits set.
        bool isFlagUnknown = raw.BatteryFlag == FlagUnknown;
        bool noBattery = !isFlagUnknown && (raw.BatteryFlag & FlagNoSystemBattery) != 0;
        bool isCharging = !isFlagUnknown && !noBattery && (raw.BatteryFlag & FlagCharging) != 0;
        bool isCriticalFlag = !isFlagUnknown && !noBattery && (raw.BatteryFlag & FlagCritical) != 0;

        if (noBattery)
        {
            string tooltip = acState == AcLineState.Online
                ? "No battery detected, running on AC power"
                : "No battery detected";

            return new BatteryStatus(
                Percentage: null,
                FillRatio: 0.0,
                IsCharging: false,
                AcLineState: acState,
                HasBattery: false,
                VisualState: BatteryVisualState.NoBattery,
                DisplayText: "No battery",
                AlertBadgeText: null,
                TooltipText: tooltip,
                AccessibleDescription: tooltip);
        }

        // Only 0..100 are valid percentages; 255 (or any value > 100) means unknown.
        int? percentage = raw.BatteryLifePercent <= 100 ? raw.BatteryLifePercent : null;

        if (percentage is null)
        {
            string suffix = isCharging
                ? ", charging"
                : acState == AcLineState.Online
                    ? ", plugged in"
                    : string.Empty;

            return new BatteryStatus(
                Percentage: null,
                FillRatio: 0.0,
                IsCharging: isCharging,
                AcLineState: acState,
                HasBattery: !isFlagUnknown,
                VisualState: BatteryVisualState.Unknown,
                DisplayText: "N/A",
                AlertBadgeText: null,
                TooltipText: $"Battery level unknown{suffix}",
                AccessibleDescription: $"Battery percentage unknown{suffix}");
        }

        int pct = percentage.Value;
        double fillRatio = pct / 100.0;
        string displayText = $"{pct}%";

        BatteryVisualState visualState;
        string? alertBadgeText = null;
        string? severityPhrase = null;

        if (!isCharging && (pct <= CriticalBatteryThresholdPercent || isCriticalFlag))
        {
            visualState = BatteryVisualState.Critical;
            alertBadgeText = "Critical";
            severityPhrase = "critical battery";
        }
        else if (!isCharging && pct <= LowBatteryThresholdPercent)
        {
            visualState = BatteryVisualState.Low;
            alertBadgeText = "Low";
            severityPhrase = "low battery";
        }
        else if (isCharging)
        {
            visualState = BatteryVisualState.Charging;
        }
        else if (acState == AcLineState.Online)
        {
            visualState = BatteryVisualState.PluggedIn;
        }
        else
        {
            visualState = BatteryVisualState.Normal;
        }

        string? powerPhrase = isCharging
            ? "charging"
            : acState == AcLineState.Online
                ? (pct == 100 ? "fully charged, plugged in" : "plugged in, not charging")
                : acState == AcLineState.Offline
                    ? "on battery power"
                    : null;

        string tooltipText = BuildDescription($"Battery {pct}%", severityPhrase, powerPhrase);
        string accessibleDescription = BuildDescription($"Battery {pct} percent", severityPhrase, powerPhrase);

        return new BatteryStatus(
            Percentage: pct,
            FillRatio: fillRatio,
            IsCharging: isCharging,
            AcLineState: acState,
            HasBattery: true,
            VisualState: visualState,
            DisplayText: displayText,
            AlertBadgeText: alertBadgeText,
            TooltipText: tooltipText,
            AccessibleDescription: accessibleDescription);
    }

    private static string BuildDescription(string lead, string? severity, string? power)
    {
        if (severity is not null && power is not null)
        {
            return $"{lead}, {severity}, {power}";
        }

        if (severity is not null)
        {
            return $"{lead}, {severity}";
        }

        if (power is not null)
        {
            return $"{lead}, {power}";
        }

        return lead;
    }
}
