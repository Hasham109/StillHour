using System.IO;
using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Services;
using Xunit;

namespace FullScreenTime.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _tempDir;

    public SettingsServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"FullScreenTimeTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void Load_MissingFile_ReturnsSafeDefaults()
    {
        string path = Path.Combine(_tempDir, "missing.json");
        var service = new SettingsService(path);

        AppSettings settings = service.Load();

        Assert.False(settings.Use24HourFormat);
        Assert.False(settings.ShowSeconds);
        Assert.True(settings.StartInFullScreen);
        Assert.False(settings.AlwaysOnTop);
        Assert.False(settings.KeepScreenAwake);
        Assert.Null(settings.PreferredMonitorDeviceName);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllPreferences()
    {
        string path = Path.Combine(_tempDir, "settings.json");
        var service = new SettingsService(path);

        var saved = new AppSettings
        {
            Use24HourFormat = true,
            ShowSeconds = true,
            StartInFullScreen = false,
            AlwaysOnTop = true,
            KeepScreenAwake = true,
            PreferredMonitorDeviceName = @"\\.\DISPLAY2"
        };

        Assert.True(service.Save(saved));
        AppSettings loaded = service.Load();

        Assert.True(loaded.Use24HourFormat);
        Assert.True(loaded.ShowSeconds);
        Assert.False(loaded.StartInFullScreen);
        Assert.True(loaded.AlwaysOnTop);
        Assert.True(loaded.KeepScreenAwake);
        Assert.Equal(@"\\.\DISPLAY2", loaded.PreferredMonitorDeviceName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    [InlineData("null")]
    [InlineData("12345")]
    public void Load_CorruptOrInvalidFile_FallsBackSafelyToDefaults(string corruptContent)
    {
        string path = Path.Combine(_tempDir, $"corrupt_{Guid.NewGuid():N}.json");
        File.WriteAllText(path, corruptContent);
        var service = new SettingsService(path);

        AppSettings loaded = service.Load();

        Assert.False(loaded.Use24HourFormat);
        Assert.False(loaded.ShowSeconds);
        Assert.True(loaded.StartInFullScreen);
        Assert.False(loaded.AlwaysOnTop);
        Assert.False(loaded.KeepScreenAwake);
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
            // Ignore temp cleanup issues.
        }
    }
}
