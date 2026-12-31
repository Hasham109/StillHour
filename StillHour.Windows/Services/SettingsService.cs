using System.IO;
using System.Text.Json;
using StillHour.Windows.Models;

namespace StillHour.Windows.Services;

/// <summary>
/// Persists UI preferences locally in JSON and falls back safely to defaults if missing or corrupt.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _settingsFilePath;
    private readonly string? _legacySettingsFilePath;

    public string SettingsFilePath => _settingsFilePath;

    public SettingsService(string? customSettingsFilePath = null)
    {
        if (!string.IsNullOrWhiteSpace(customSettingsFilePath))
        {
            _settingsFilePath = customSettingsFilePath;
        }
        else
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _settingsFilePath = Path.Combine(appData, "StillHour", "settings.json");
            _legacySettingsFilePath = Path.Combine(appData, "FullScreenTime", "settings.json");
        }
    }

    public AppSettings Load()
    {
        try
        {
            string? pathToRead = File.Exists(_settingsFilePath)
                ? _settingsFilePath
                : (_legacySettingsFilePath is not null && File.Exists(_legacySettingsFilePath)
                    ? _legacySettingsFilePath
                    : null);

            if (pathToRead is null)
            {
                return new AppSettings();
            }

            string json = File.ReadAllText(pathToRead);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new AppSettings();
            }

            var loaded = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);
            if (loaded is null)
            {
                return new AppSettings();
            }

            loaded.Sanitize();
            return loaded;
        }
        catch
        {
            // Missing, unreadable, or corrupt preferences safely restore defaults.
            return new AppSettings();
        }
    }

    public bool Save(AppSettings settings)
    {
        try
        {
            string? directory = Path.GetDirectoryName(_settingsFilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(settings, SerializerOptions);
            string tempPath = $"{_settingsFilePath}.{Guid.NewGuid():N}.tmp";

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _settingsFilePath, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
