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

    private static int _legacyMigrated;

    // Velopack owns %LocalAppData%\SimpleSalatReminder (the installer recreates that
    // root on install/overwrite), so user data must live outside it — Roaming is the
    // conventional per-user location for app settings.
    public static string AppDataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SimpleSalatReminder");

    public static string SettingsPath => Path.Combine(AppDataDir, "settings.json");
    public static string CachePath => Path.Combine(AppDataDir, "prayer-cache.json");

    public static AppSettings Load()
    {
        MigrateLegacyData();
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

            // "Adhan Melody 1/2" options were retired from the UI; remap stored selections.
            if (loaded.AdhanSound is AdhanSound.Adhan1 or AdhanSound.Adhan2)
            {
                loaded.AdhanSound = AdhanSound.NasserAlQatami;
            }

            return loaded;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        MigrateLegacyData();
        Directory.CreateDirectory(AppDataDir);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPath, json);
    }

    public static void SaveCache(ServiceData data)
    {
        try
        {
            MigrateLegacyData();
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
            MigrateLegacyData();
            if (!File.Exists(CachePath)) return null;
            var json = File.ReadAllText(CachePath);
            return Newtonsoft.Json.JsonConvert.DeserializeObject<ServiceData>(json);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// One-time best-effort copy of any pre-0.1.0 data files from the legacy
    /// LocalAppData location into the Roaming location.
    /// </summary>
    private static void MigrateLegacyData()
    {
        if (Interlocked.Exchange(ref _legacyMigrated, 1) == 1) return;
        try
        {
            var legacyDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SimpleSalatReminder");
            foreach (var name in new[] { "settings.json", "prayer-cache.json" })
            {
                var src = Path.Combine(legacyDir, name);
                var dst = Path.Combine(AppDataDir, name);
                if (File.Exists(src) && !File.Exists(dst))
                {
                    Directory.CreateDirectory(AppDataDir);
                    File.Copy(src, dst, overwrite: false);
                }
            }
        }
        catch
        {
            // Migration is best-effort; defaults apply if it fails.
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
