using AwqatSalaat.Data;
using System.Text.Json.Serialization;

namespace SimpleSalatReminder.Models;

public enum FixedViewMode
{
    TrayAndMiniPill,
    TrayOnly
}

public enum PillLayoutMode
{
    Standard,
    Compact,
    Minimal
}

public enum PillAnchor
{
    BottomRight,
    BottomLeft,
    TopRight,
    TopLeft,
    Custom
}

public enum AppThemeMode
{
    Auto,
    Dark,
    Light
}

public class PrayerReminderConfig
{
    public int TimeAdjustmentMinutes { get; set; }
    public bool UseGlobalPreAdhan { get; set; } = true;
    public int PreAdhanMinutes { get; set; } = 10;
    public bool EnableIqamah { get; set; } = true;
    public int IqamahMinutesAfterAdhan { get; set; } = 20;
    public bool UseGlobalPreIqamah { get; set; } = true;
    public int PreIqamahMinutes { get; set; } = 2;
    public bool ShowInList { get; set; } = true;
    public bool UseStandardAdhan { get; set; } = true;
    public string CustomAdhanFile { get; set; } = string.Empty;
}

public class AppearanceSettings
{
    public FixedViewMode ViewMode { get; set; } = FixedViewMode.TrayAndMiniPill;
    public PillLayoutMode PillLayout { get; set; } = PillLayoutMode.Standard;
    public bool ShowPrayerName { get; set; } = true;
    public bool ShowPrayerTime { get; set; } = true;
    public bool ShowCountdown { get; set; } = true;
    public bool ShowSeconds { get; set; } = true;
    public bool ShowIqamahBadge { get; set; } = true;
    public double FontSize { get; set; } = 12.0;
    public double Opacity { get; set; } = 0.94;
    public double CornerRadius { get; set; } = 10.0;
    public AppThemeMode Theme { get; set; } = AppThemeMode.Auto;
    public string PreAdhanColorHex { get; set; } = "#FFD97706";
    public string IqamahColorHex { get; set; } = "#FF059669";
    public string PreIqamahColorHex { get; set; } = "#FFDC2626";
    public PillAnchor Anchor { get; set; } = PillAnchor.BottomRight;
    public double? CustomLeft { get; set; }
    public double? CustomTop { get; set; }
    public bool AutoHideInFullscreen { get; set; } = true;
}

public class AppSettings
{
    public bool IsConfigured { get; set; }
    public string DisplayLanguage { get; set; } = "en";
    public bool LaunchOnWindowsStartup { get; set; } = false;

    // Service & Location
    public PrayerTimesService Service { get; set; } = PrayerTimesService.QCH;
    public LocationDetectionMode LocationDetection { get; set; } = LocationDetectionMode.ByQuery;
    public string CountryCode { get; set; } = "QA";
    public string City { get; set; } = "Doha";
    public string ZipCode { get; set; } = string.Empty;
    public decimal Latitude { get; set; } = 25.3108807m;
    public decimal Longitude { get; set; } = 51.5081812m;
    public string CalculationMethodId { get; set; } = "QATAR";
    public School School { get; set; } = School.Standard;
    public HighLatitudeMethod HighLatitudeMethod { get; set; } = HighLatitudeMethod.Default;
    public int QchCity { get; set; } = 3;

    // Date & Time Format
    public CalendarType CalendarType { get; set; } = CalendarType.UmAlQura;
    public int HijriAdjustment { get; set; } = 0;
    public string ShortTimePattern { get; set; } = string.Empty;

    // Sound defaults (relative paths into the app's shipped Sounds folder)
    public const string DefaultPreAdhanSoundFile = @"Sounds\birds_chirping.mp3";
    public const string DefaultIqamahSoundFile = @"Sounds\qad_qamatis_salah.mp3";
    /// <summary>Iqamah default from builds before the real phrase clips shipped.</summary>
    public const string LegacyIqamahSoundDefault = @"Sounds\birds_chirping.mp3";

    // Pre-Adhan Reminder (Global)
    public int GlobalPreAdhanMinutes { get; set; } = 10;
    public bool EnablePreAdhanSound { get; set; } = true;
    public string PreAdhanSoundFile { get; set; } = DefaultPreAdhanSoundFile;
    public bool RepeatPreAdhanSound { get; set; } = false;
    public bool EnablePreAdhanToast { get; set; } = true;

    // At Adhan
    public AdhanSound AdhanSound { get; set; } = AdhanSound.NasserAlQatami;
    public string CustomAdhanFile { get; set; } = string.Empty;
    public string CustomFajrAdhanFile { get; set; } = string.Empty;
    public bool EnableAdhanToast { get; set; } = true;

    // Iqamah (Post-Adhan)
    public bool EnableIqamah { get; set; } = true;
    public int GlobalPreIqamahMinutes { get; set; } = 2;
    public bool EnablePreIqamahSound { get; set; } = true;
    public bool EnableIqamahSound { get; set; } = true;
    public string IqamahSoundFile { get; set; } = DefaultIqamahSoundFile;
    public bool EnableIqamahToast { get; set; } = true;
    /// <summary>Guards the one-time Iqamah sound default migration so deliberate re-picks survive.</summary>
    public bool IqamahSoundDefaultMigrated { get; set; }

    public Dictionary<string, PrayerReminderConfig> Prayers { get; set; } = CreateDefaultPrayerConfigs();
    public AppearanceSettings Appearance { get; set; } = new();

    public static Dictionary<string, PrayerReminderConfig> CreateDefaultPrayerConfigs() => new()
    {
        [nameof(PrayerTimes.Fajr)] = new PrayerReminderConfig { IqamahMinutesAfterAdhan = 20, EnableIqamah = true },
        [nameof(PrayerTimes.Shuruq)] = new PrayerReminderConfig { IqamahMinutesAfterAdhan = 0, EnableIqamah = false, ShowInList = true },
        [nameof(PrayerTimes.Dhuhr)] = new PrayerReminderConfig { IqamahMinutesAfterAdhan = 15, EnableIqamah = true },
        [nameof(PrayerTimes.Asr)] = new PrayerReminderConfig { IqamahMinutesAfterAdhan = 20, EnableIqamah = true },
        [nameof(PrayerTimes.Maghrib)] = new PrayerReminderConfig { IqamahMinutesAfterAdhan = 10, EnableIqamah = true },
        [nameof(PrayerTimes.Isha)] = new PrayerReminderConfig { IqamahMinutesAfterAdhan = 20, EnableIqamah = true },
    };

    public PrayerReminderConfig GetPrayer(string key)
    {
        if (!Prayers.TryGetValue(key, out var cfg))
        {
            cfg = new PrayerReminderConfig { EnableIqamah = key != nameof(PrayerTimes.Shuruq) };
            Prayers[key] = cfg;
        }
        return cfg;
    }

    public int EffectivePreAdhanMinutes(string key)
    {
        if (key == nameof(PrayerTimes.Shuruq)) return 0;
        var cfg = GetPrayer(key);
        return Math.Clamp(cfg.UseGlobalPreAdhan ? GlobalPreAdhanMinutes : cfg.PreAdhanMinutes, 0, 120);
    }

    public int EffectiveIqamahMinutes(string key)
    {
        if (!EnableIqamah || key == nameof(PrayerTimes.Shuruq)) return 0;
        var cfg = GetPrayer(key);
        return cfg.EnableIqamah ? Math.Clamp(cfg.IqamahMinutesAfterAdhan, 0, 90) : 0;
    }

    public int EffectivePreIqamahMinutes(string key)
    {
        var iqamah = EffectiveIqamahMinutes(key);
        if (iqamah <= 0) return 0;
        var cfg = GetPrayer(key);
        var val = cfg.UseGlobalPreIqamah ? GlobalPreIqamahMinutes : cfg.PreIqamahMinutes;
        return Math.Clamp(val, 0, Math.Max(0, iqamah - 1));
    }

    [JsonIgnore]
    public static readonly string[] OrderedPrayerKeys =
    [
        nameof(PrayerTimes.Fajr),
        nameof(PrayerTimes.Shuruq),
        nameof(PrayerTimes.Dhuhr),
        nameof(PrayerTimes.Asr),
        nameof(PrayerTimes.Maghrib),
        nameof(PrayerTimes.Isha)
    ];
}
