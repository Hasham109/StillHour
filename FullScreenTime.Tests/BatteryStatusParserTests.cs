using System.Runtime.InteropServices;
using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Native;
using FullScreenTime.Windows.Services;
using Xunit;

namespace FullScreenTime.Tests;

public sealed class BatteryStatusParserTests
{
    [Fact]
    public void SystemPowerStatus_HasExactWin32StructSize()
    {
        Assert.Equal(12, Marshal.SizeOf<NativePowerMethods.SystemPowerStatus>());
    }

    [Theory]
    [InlineData(0, 0.0, BatteryVisualState.Critical)]
    [InlineData(5, 0.05, BatteryVisualState.Critical)]
    [InlineData(6, 0.06, BatteryVisualState.Low)]
    [InlineData(15, 0.15, BatteryVisualState.Low)]
    [InlineData(16, 0.16, BatteryVisualState.Normal)]
    [InlineData(42, 0.42, BatteryVisualState.Normal)]
    [InlineData(100, 1.0, BatteryVisualState.Normal)]
    public void Parse_OnBatteryPower_ComputesExactPercentageFillAndSeverity(
        byte percent,
        double expectedFill,
        BatteryVisualState expectedState)
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOffline,
            BatteryFlag: 0,
            BatteryLifePercent: percent,
            SystemStatusFlag: 0,
            BatteryLifeTime: 3600,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Equal(percent, status.Percentage);
        Assert.Equal(expectedFill, status.FillRatio, precision: 4);
        Assert.Equal($"{percent}%", status.DisplayText);
        Assert.Equal(expectedState, status.VisualState);
        Assert.False(status.IsCharging);
        Assert.False(status.IsPluggedInNotCharging);
        Assert.True(status.HasBattery);
        Assert.Contains("on battery power", status.TooltipText);
        Assert.Contains($"{percent} percent", status.AccessibleDescription);
    }

    [Fact]
    public void Parse_ChargingBitSet_ShowsChargingAndBolt()
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOnline,
            BatteryFlag: BatteryStatusParser.FlagHigh | BatteryStatusParser.FlagCharging,
            BatteryLifePercent: 85,
            SystemStatusFlag: 0,
            BatteryLifeTime: uint.MaxValue,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Equal(85, status.Percentage);
        Assert.Equal("85%", status.DisplayText);
        Assert.True(status.IsCharging);
        Assert.False(status.IsPluggedInNotCharging);
        Assert.Equal(BatteryVisualState.Charging, status.VisualState);
        Assert.Null(status.AlertBadgeText);
        Assert.Equal("Battery 85%, charging", status.TooltipText);
        Assert.Equal("Battery 85 percent, charging", status.AccessibleDescription);
    }

    [Fact]
    public void Parse_AcConnectedWithoutChargingBit_DistinguishesPluggedInFromCharging()
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOnline,
            BatteryFlag: BatteryStatusParser.FlagHigh,
            BatteryLifePercent: 80,
            SystemStatusFlag: 0,
            BatteryLifeTime: uint.MaxValue,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Equal(80, status.Percentage);
        Assert.False(status.IsCharging);
        Assert.True(status.IsPluggedInNotCharging);
        Assert.Equal(BatteryVisualState.PluggedIn, status.VisualState);
        Assert.Contains("plugged in, not charging", status.TooltipText);
        Assert.DoesNotContain(", charging", status.TooltipText);
    }

    [Fact]
    public void Parse_FullBatteryOnAcWithoutChargingBit_ShowsPluggedInFullyCharged()
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOnline,
            BatteryFlag: BatteryStatusParser.FlagHigh,
            BatteryLifePercent: 100,
            SystemStatusFlag: 0,
            BatteryLifeTime: uint.MaxValue,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Equal("100%", status.DisplayText);
        Assert.False(status.IsCharging);
        Assert.True(status.IsPluggedInNotCharging);
        Assert.Equal(BatteryVisualState.PluggedIn, status.VisualState);
        Assert.Contains("fully charged, plugged in", status.TooltipText);
    }

    [Fact]
    public void Parse_NoSystemBatteryFlag_ReturnsNoBatteryWithoutFakePercentage()
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOnline,
            BatteryFlag: BatteryStatusParser.FlagNoSystemBattery,
            BatteryLifePercent: BatteryStatusParser.PercentUnknown,
            SystemStatusFlag: 0,
            BatteryLifeTime: uint.MaxValue,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Null(status.Percentage);
        Assert.Equal(0.0, status.FillRatio);
        Assert.False(status.HasBattery);
        Assert.False(status.IsCharging);
        Assert.False(status.IsPluggedInNotCharging);
        Assert.Equal(BatteryVisualState.NoBattery, status.VisualState);
        Assert.Equal("No battery", status.DisplayText);
        Assert.DoesNotContain("255", status.DisplayText);
    }

    [Fact]
    public void Parse_UnknownPercentage255_ReturnsNAAndNeverShows255Percent()
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcUnknown,
            BatteryFlag: 0,
            BatteryLifePercent: BatteryStatusParser.PercentUnknown,
            SystemStatusFlag: 0,
            BatteryLifeTime: uint.MaxValue,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Null(status.Percentage);
        Assert.Equal(0.0, status.FillRatio);
        Assert.Equal(BatteryVisualState.Unknown, status.VisualState);
        Assert.Equal("N/A", status.DisplayText);
        Assert.DoesNotContain("255", status.DisplayText);
    }

    [Fact]
    public void Parse_UnknownBatteryFlag255_DoesNotMisinterpretBitFlagsAsChargingOrNoBattery()
    {
        // 255 (0xFF) has bits 128, 8, 4, 2, 1 all set; parser must treat 255 as unknown first.
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOffline,
            BatteryFlag: BatteryStatusParser.FlagUnknown,
            BatteryLifePercent: 60,
            SystemStatusFlag: 0,
            BatteryLifeTime: uint.MaxValue,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Equal(60, status.Percentage);
        Assert.Equal("60%", status.DisplayText);
        Assert.False(status.IsCharging);
        Assert.Equal(BatteryVisualState.Normal, status.VisualState);
        Assert.True(status.HasBattery);
    }

    [Fact]
    public void Parse_LowAndCriticalStates_ProvideNonColorTextBadges()
    {
        var low = BatteryStatusParser.Parse(new RawPowerStatus(0, 2, 12, 0, 600, uint.MaxValue));
        var critical = BatteryStatusParser.Parse(new RawPowerStatus(0, 4, 4, 0, 120, uint.MaxValue));

        Assert.Equal("Low", low.AlertBadgeText);
        Assert.Contains("low battery", low.AccessibleDescription);
        Assert.Equal("Critical", critical.AlertBadgeText);
        Assert.Contains("critical battery", critical.AccessibleDescription);
    }

    [Fact]
    public void Parse_CriticalBatteryFlagEvenAbove5Percent_MarksCriticalWhenNotCharging()
    {
        var raw = new RawPowerStatus(
            AcLineStatus: BatteryStatusParser.AcOffline,
            BatteryFlag: BatteryStatusParser.FlagCritical,
            BatteryLifePercent: 7,
            SystemStatusFlag: 0,
            BatteryLifeTime: 180,
            BatteryFullLifeTime: uint.MaxValue);

        BatteryStatus status = BatteryStatusParser.Parse(raw);

        Assert.Equal(BatteryVisualState.Critical, status.VisualState);
        Assert.Equal("Critical", status.AlertBadgeText);
    }
}
