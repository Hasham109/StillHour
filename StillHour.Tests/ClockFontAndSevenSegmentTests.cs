using System.IO;
using StillHour.Windows.Controls;
using StillHour.Windows.Models;
using StillHour.Windows.Services;
using StillHour.Windows.ViewModels;
using Xunit;

namespace StillHour.Tests;

public sealed class ClockFontAndSevenSegmentTests : IDisposable
{
    private readonly string _tempDir;

    public ClockFontAndSevenSegmentTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"StillHourFontTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void SevenSegmentGlyphs_MapsAllDigitsAccurately()
    {
        Assert.Equal(SevenSegmentMask.All & ~SevenSegmentMask.G, SevenSegmentGlyphs.GetMask('0'));
        Assert.Equal(SevenSegmentMask.B | SevenSegmentMask.C, SevenSegmentGlyphs.GetMask('1'));
        Assert.Equal(SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.G | SevenSegmentMask.E | SevenSegmentMask.D, SevenSegmentGlyphs.GetMask('2'));
        Assert.Equal(SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.G | SevenSegmentMask.C | SevenSegmentMask.D, SevenSegmentGlyphs.GetMask('3'));
        Assert.Equal(SevenSegmentMask.F | SevenSegmentMask.G | SevenSegmentMask.B | SevenSegmentMask.C, SevenSegmentGlyphs.GetMask('4'));
        Assert.Equal(SevenSegmentMask.A | SevenSegmentMask.F | SevenSegmentMask.G | SevenSegmentMask.C | SevenSegmentMask.D, SevenSegmentGlyphs.GetMask('5'));
        Assert.Equal(SevenSegmentMask.A | SevenSegmentMask.F | SevenSegmentMask.G | SevenSegmentMask.E | SevenSegmentMask.D | SevenSegmentMask.C, SevenSegmentGlyphs.GetMask('6'));
        Assert.Equal(SevenSegmentMask.A | SevenSegmentMask.B | SevenSegmentMask.C, SevenSegmentGlyphs.GetMask('7'));
        Assert.Equal(SevenSegmentMask.All, SevenSegmentGlyphs.GetMask('8'));
        Assert.Equal(SevenSegmentMask.All & ~SevenSegmentMask.E, SevenSegmentGlyphs.GetMask('9'));
        Assert.Equal(SevenSegmentMask.G, SevenSegmentGlyphs.GetMask('-'));
        Assert.Equal(SevenSegmentMask.None, SevenSegmentGlyphs.GetMask('?'));
    }

    [Fact]
    public void SevenSegmentGlyphs_WidthIsStrictlyTabularAndAccountsForSlant()
    {
        double narrowDigits = SevenSegmentGlyphs.MeasureNormalizedWidth("11:11:11");
        double wideDigits = SevenSegmentGlyphs.MeasureNormalizedWidth("88:88:88");
        double slanted = SevenSegmentGlyphs.MeasureNormalizedWidth("88:88:88", slantDegrees: 7.5);

        Assert.Equal(narrowDigits, wideDigits, 6);
        Assert.True(slanted > wideDigits, "Slanted display width must include extra horizontal overhang.");
    }

    [Fact]
    public void ClockFontCatalog_CyclesThroughAllPresetsAndFallsBackSafely()
    {
        Assert.Equal(7, ClockFontCatalog.All.Count);
        Assert.Equal(ClockFontStyle.ModernSans, ClockFontCatalog.ParseOrDefault(null));
        Assert.Equal(ClockFontStyle.ModernSans, ClockFontCatalog.ParseOrDefault("NotARealFont"));
        Assert.Equal(ClockFontStyle.SevenSegment, ClockFontCatalog.ParseOrDefault("SevenSegment"));

        ClockFontStyle style = ClockFontCatalog.All[0].Style;
        var visited = new HashSet<ClockFontStyle> { style };

        for (int i = 0; i < ClockFontCatalog.All.Count; i++)
        {
            style = ClockFontCatalog.GetNext(style);
            visited.Add(style);
        }

        Assert.Equal(ClockFontCatalog.All.Count, visited.Count);
        Assert.Equal(ClockFontCatalog.All[0].Style, style);
    }

    [Fact]
    public void MainViewModel_SelectsCyclesPersistsAndResetsClockFont()
    {
        string path = Path.Combine(_tempDir, "font_settings.json");
        var settingsService = new SettingsService(path);
        var clockService = new ClockService(dispatcher: null, localNow: () => new DateTime(2026, 12, 31, 14, 30, 0));
        var batteryService = new BatteryStatusService();
        var monitorService = new DisplayMonitorService();
        var keepAwakeService = new KeepAwakeService();
        var timerService = new TimerService();

        using var vm = new MainViewModel(settingsService, clockService, batteryService, monitorService, keepAwakeService, timerService);

        Assert.Equal(ClockFontStyle.ModernSans, vm.ClockFontStyleValue);
        Assert.False(vm.IsSevenSegmentFont);

        // Cycle once -> 7-Segment Digital
        vm.CycleClockFontCommand.Execute(null);
        Assert.Equal(ClockFontStyle.SevenSegment, vm.ClockFontStyleValue);
        Assert.True(vm.IsSevenSegmentFont);
        Assert.Equal(0.0, vm.SevenSegmentSlantDegrees);

        // Cycle again -> 7-Segment Retro Slanted
        vm.CycleClockFontCommand.Execute(null);
        Assert.Equal(ClockFontStyle.SevenSegmentSlanted, vm.ClockFontStyleValue);
        Assert.True(vm.IsSevenSegmentFont);
        Assert.True(vm.SevenSegmentSlantDegrees > 0.0);

        // Persisted cleanly to JSON
        AppSettings reloaded = settingsService.Load();
        Assert.Equal(nameof(ClockFontStyle.SevenSegmentSlanted), reloaded.Layout.ClockFont);

        // Reset restores ModernSans
        vm.ResetLayoutToDefaults();
        Assert.Equal(ClockFontStyle.ModernSans, vm.ClockFontStyleValue);
        Assert.False(vm.IsSevenSegmentFont);
    }

    [Fact]
    public void ClockMotionCatalog_CyclesAndPersistsMotionStyle()
    {
        string path = Path.Combine(_tempDir, "motion_settings.json");
        var settingsService = new SettingsService(path);
        var clockService = new ClockService(dispatcher: null, localNow: () => new DateTime(2026, 12, 31, 14, 30, 0));
        var batteryService = new BatteryStatusService();
        var monitorService = new DisplayMonitorService();
        var keepAwakeService = new KeepAwakeService();
        var timerService = new TimerService();

        using var vm = new MainViewModel(settingsService, clockService, batteryService, monitorService, keepAwakeService, timerService);

        Assert.Equal(ClockMotionStyle.SplitFlap, vm.ClockMotionStyleValue);
        Assert.True(vm.IsClockColonAnimated);

        vm.CycleClockMotionCommand.Execute(null);
        Assert.Equal(ClockMotionStyle.RollerSlide, vm.ClockMotionStyleValue);

        vm.CycleClockMotionCommand.Execute(null);
        Assert.Equal(ClockMotionStyle.CalmFade, vm.ClockMotionStyleValue);

        vm.CycleClockMotionCommand.Execute(null);
        Assert.Equal(ClockMotionStyle.None, vm.ClockMotionStyleValue);
        Assert.False(vm.IsClockColonAnimated);

        AppSettings reloaded = settingsService.Load();
        Assert.Equal(nameof(ClockMotionStyle.None), reloaded.Layout.ClockMotion);

        vm.ResetLayoutToDefaults();
        Assert.Equal(ClockMotionStyle.SplitFlap, vm.ClockMotionStyleValue);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup errors.
        }
    }
}
