using System.IO;
using StillHour.Windows.Models;
using StillHour.Windows.Services;
using StillHour.Windows.ViewModels;
using Xunit;

namespace StillHour.Tests;

public sealed class CanvasLayoutEditorTests : IDisposable
{
    private readonly string _tempDir;

    public CanvasLayoutEditorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"StillHourLayoutTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void ComputeClampedPlacement_NeverPlacesWidgetOffScreen()
    {
        var farTopLeft = new ElementLayout { CenterX = 0.0, CenterY = 0.0, Scale = 1.0 };
        var farBottomRight = new ElementLayout { CenterX = 1.0, CenterY = 1.0, Scale = 1.0 };

        CanvasPlacement tl = CanvasLayoutMath.ComputeClampedPlacement(1280, 720, 300, 120, 16, farTopLeft);
        CanvasPlacement br = CanvasLayoutMath.ComputeClampedPlacement(1280, 720, 300, 120, 16, farBottomRight);

        Assert.Equal(16, tl.Left);
        Assert.Equal(16, tl.Top);
        Assert.Equal(1280 - 16 - 300, br.Left);
        Assert.Equal(720 - 16 - 120, br.Top);
    }

    [Fact]
    public void ComputeDraggedCenter_MagneticallySnapsToCenterWhenEnabled()
    {
        // Proposed center 5px off exact center (640, 360) -> snaps cleanly when enabled
        DragSnapResult snapped = CanvasLayoutMath.ComputeDraggedCenter(
            canvasWidth: 1280,
            canvasHeight: 720,
            elementWidth: 260,
            elementHeight: 110,
            safeMargin: 16,
            proposedCenterXDip: 645,
            proposedCenterYDip: 355,
            snapToGuides: true);

        Assert.True(snapped.SnappedToVerticalCenterGuide);
        Assert.True(snapped.SnappedToHorizontalCenterGuide);
        Assert.Equal(0.5, snapped.NormalizedCenterX, 4);
        Assert.Equal(0.5, snapped.NormalizedCenterY, 4);

        // With snapping disabled, exact dragged position is preserved
        DragSnapResult free = CanvasLayoutMath.ComputeDraggedCenter(
            canvasWidth: 1280,
            canvasHeight: 720,
            elementWidth: 260,
            elementHeight: 110,
            safeMargin: 16,
            proposedCenterXDip: 645,
            proposedCenterYDip: 355,
            snapToGuides: false);

        Assert.False(free.SnappedToVerticalCenterGuide);
        Assert.False(free.SnappedToHorizontalCenterGuide);
        Assert.NotEqual(0.5, free.NormalizedCenterX);
    }

    [Theory]
    [InlineData(1, 1, 60, 60)]    // Bottom-right pulled outward
    [InlineData(-1, -1, -60, -60)] // Top-left pulled outward
    [InlineData(1, -1, 60, -60)]   // Top-right pulled outward
    [InlineData(-1, 1, -60, 60)]   // Bottom-left pulled outward
    public void ComputeResizedScale_AllFourCornersGrowOutwardAndClamp(
        double signX,
        double signY,
        double dx,
        double dy)
    {
        double grown = CanvasLayoutMath.ComputeResizedScale(1.0, dx, dy, signX, signY, 150.0);
        double shrunk = CanvasLayoutMath.ComputeResizedScale(1.0, -dx, -dy, signX, signY, 150.0);

        Assert.True(grown > 1.0);
        Assert.True(shrunk < 1.0);
        Assert.Equal(ElementLayout.MaxScale, CanvasLayoutMath.ComputeResizedScale(1.0, dx * 20, dy * 20, signX, signY, 150.0));
        Assert.Equal(ElementLayout.MinScale, CanvasLayoutMath.ComputeResizedScale(1.0, -dx * 20, -dy * 20, signX, signY, 150.0));
    }

    [Fact]
    public void LayoutSettings_SanitizeRepairsInvalidValuesAndPersistsRoundTrip()
    {
        string path = Path.Combine(_tempDir, "layout_settings.json");
        var service = new SettingsService(path);

        var settings = new AppSettings
        {
            LastTimerDurationSeconds = 900,
            TimerSoundEnabled = false,
            Layout = new InterfaceLayoutSettings
            {
                UseCustomLayout = true,
                ShowDate = false,
                ShowTimer = true,
                DisplayBrightness = 0.70,
                TimeFontWeight = "Light",
                Time = new ElementLayout { CenterX = 0.30, CenterY = 0.40, Scale = 1.45 },
                Battery = new ElementLayout { CenterX = 0.15, CenterY = 0.88, Scale = 1.25 }
            }
        };

        Assert.True(service.Save(settings));
        AppSettings loaded = service.Load();

        Assert.Equal(900, loaded.LastTimerDurationSeconds);
        Assert.False(loaded.TimerSoundEnabled);
        Assert.True(loaded.Layout.UseCustomLayout);
        Assert.False(loaded.Layout.ShowDate);
        Assert.True(loaded.Layout.ShowTimer);
        Assert.Equal(0.70, loaded.Layout.DisplayBrightness, 2);
        Assert.Equal("Light", loaded.Layout.TimeFontWeight);
        Assert.Equal(0.30, loaded.Layout.Time.CenterX, 3);
        Assert.Equal(1.45, loaded.Layout.Time.Scale, 3);
        Assert.Equal(1.25, loaded.Layout.Battery.Scale, 3);

        // Corrupt out-of-range fields sanitize cleanly
        loaded.Layout.DisplayBrightness = 9.0;
        loaded.Layout.TimeFontWeight = "UnknownWeight";
        loaded.Layout.Time.Scale = -5.0;
        loaded.Layout.Time.CenterX = double.NaN;
        loaded.Sanitize();

        Assert.Equal(InterfaceLayoutSettings.MaxBrightness, loaded.Layout.DisplayBrightness);
        Assert.Equal("SemiBold", loaded.Layout.TimeFontWeight);
        Assert.Equal(ElementLayout.MinScale, loaded.Layout.Time.Scale);
        Assert.InRange(loaded.Layout.Time.CenterX, 0.0, 1.0);
    }

    [Fact]
    public void MainViewModel_DragResizeAndResetLayout_PersistAndRestoreDefaults()
    {
        string path = Path.Combine(_tempDir, "vm_layout.json");
        var settingsService = new SettingsService(path);
        var clockService = new ClockService(dispatcher: null, localNow: () => new DateTime(2026, 12, 31, 10, 0, 0));
        var batteryService = new BatteryStatusService();
        var monitorService = new DisplayMonitorService();
        var keepAwakeService = new KeepAwakeService();
        var timerService = new TimerService();

        using var vm = new MainViewModel(settingsService, clockService, batteryService, monitorService, keepAwakeService, timerService);

        vm.SetElementScale(CanvasElementId.Time, 1.35, persist: true);
        vm.ApplyTimerPresetCommand.Execute(15);

        // Resizing alone preserves centered/anchored positioning while flagging HasAnyLayoutCustomization
        Assert.False(vm.UseCustomLayout);
        Assert.True(vm.HasAnyLayoutCustomization);
        Assert.True(vm.ShowTimer);
        Assert.Equal("135%", vm.TimeScaleText);
        Assert.Equal("15:00", vm.TimerSnapshot.FormattedTime);

        // Dragging / setting a custom center activates UseCustomLayout
        vm.SetElementCenter(CanvasElementId.Time, 0.35, 0.30, persist: true);
        Assert.True(vm.UseCustomLayout);

        AppSettings persisted = settingsService.Load();
        Assert.True(persisted.Layout.UseCustomLayout);
        Assert.Equal(0.35, persisted.Layout.Time.CenterX, 3);
        Assert.Equal(1.35, persisted.Layout.Time.Scale, 3);
        Assert.Equal(900, persisted.LastTimerDurationSeconds);

        vm.ResetLayoutToDefaults();
        Assert.False(vm.UseCustomLayout);
        Assert.False(vm.HasAnyLayoutCustomization);
        Assert.Equal("100%", vm.TimeScaleText);
        Assert.True(vm.ShowDate);
        Assert.True(vm.ShowBattery);
        Assert.Equal(1.0, vm.DisplayBrightness, 2);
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
