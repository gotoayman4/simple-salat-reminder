using AwqatSalaat.Data;
using AwqatSalaat.Helpers;
using AwqatSalaat.Services;
using SimpleSalatReminder.Models;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SimpleSalatReminder.Services;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string AppDataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SimpleSalatReminder");

    public static string SettingsPath => Path.Combine(AppDataDir, "settings.json");
    public static string CachePath => Path.Combine(AppDataDir, "prayer-cache.json");

    public static AppSettings Load()
    {
        Directory.CreateDirectory(AppDataDir);

        if (!File.Exists(SettingsPath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(SettingsPath);
            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (loaded is null) return new AppSettings();

            // Ensure all 6 prayer keys exist
            foreach (var def in AppSettings.CreateDefaultPrayerConfigs())
            {
                loaded.Prayers.TryAdd(def.Key, def.Value);
            }

            loaded.Appearance ??= new AppearanceSettings();
            return loaded;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppDataDir);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPath, json);
    }

    public static void SaveCache(ServiceData data)
    {
        try
        {
            Directory.CreateDirectory(AppDataDir);
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(data);
            File.WriteAllText(CachePath, json);
        }
        catch
        {
            // Cache failures should never crash the app
        }
    }

    public static ServiceData? LoadCache()
    {
        try
        {
            if (!File.Exists(CachePath)) return null;
            var json = File.ReadAllText(CachePath);
            return Newtonsoft.Json.JsonConvert.DeserializeObject<ServiceData>(json);
        }
        catch
        {
            return null;
        }
    }

    public static void SyncToCommonSettings(AppSettings s)
    {
        var common = AwqatSalaat.Properties.Settings.Default;
        common.DisplayLanguage = s.DisplayLanguage;
        common.Service = s.Service;
        common.LocationDetection = s.LocationDetection;
        common.CountryCode = s.CountryCode;
        common.City = s.City;
        common.ZipCode = s.ZipCode;
        common.Latitude = s.Latitude;
        common.Longitude = s.Longitude;
        common.MethodString = s.CalculationMethodId;
        common.School = s.School;
        common.HighLatitudeMethod = s.HighLatitudeMethod;
        common.QchCity = s.QchCity;
        common.CalendarType = s.CalendarType;
        common.HijriAdjustment = s.HijriAdjustment;
        common.ShortTimePattern = s.ShortTimePattern;
        common.AdhanSound = s.AdhanSound;
        common.AdhanSoundFile = s.CustomAdhanFile;
        common.AdhanFajrSoundFile = s.CustomFajrAdhanFile;
        common.IsConfigured = s.IsConfigured;

        LocaleManager.Default.Current = string.IsNullOrWhiteSpace(s.DisplayLanguage) ? "en" : s.DisplayLanguage;
    }
}
