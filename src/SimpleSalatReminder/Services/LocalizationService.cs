using AwqatSalaat.Helpers;

namespace SimpleSalatReminder.Services;

public static partial class LocalizationService
{
    private static readonly Dictionary<string, string> En = new()
    {
        ["App.Title"] = "Simple Salat Reminder",
        ["App.SettingsTitle"] = "Simple Salat Reminder — Settings",
        ["Common.Save"] = "Save & Apply",
        ["Common.Cancel"] = "Cancel",
        ["Common.Browse"] = "Browse...",
        ["Common.Test"] = "Test",
        ["Common.Stop"] = "Stop",
        ["Common.Dismiss"] = "Dismiss",
        ["Common.Mute"] = "Mute",
        ["Common.Refresh"] = "Refresh Times",
        ["Common.Settings"] = "Settings...",
        ["Common.Quit"] = "Quit",
        ["Common.MinShort"] = "m",
        ["Flyout.RefreshTip"] = "Refresh",
        ["Flyout.SettingsTip"] = "Settings",

        // Enums
        ["Enum.FixedViewMode.TrayAndMiniPill"] = "Tray + Floating Mini-Pill",
        ["Enum.FixedViewMode.TrayOnly"] = "Tray Icon Only",
        ["Enum.PillLayoutMode.Standard"] = "Standard (2 lines)",
        ["Enum.PillLayoutMode.Compact"] = "Compact (1 line)",
        ["Enum.PillLayoutMode.Minimal"] = "Minimal (Countdown only)",
        ["Enum.PillAnchor.BottomRight"] = "Bottom Right",
        ["Enum.PillAnchor.BottomLeft"] = "Bottom Left",
        ["Enum.PillAnchor.TopRight"] = "Top Right",
        ["Enum.PillAnchor.TopLeft"] = "Top Left",
        ["Enum.PillAnchor.Custom"] = "Custom (Dragged)",
        ["Enum.AppThemeMode.Auto"] = "Auto (System)",
        ["Enum.AppThemeMode.Dark"] = "Dark",
        ["Enum.AppThemeMode.Light"] = "Light",
        ["Enum.CalendarType.UmAlQura"] = "Umm Al-Qura",
        ["Enum.CalendarType.Hijri"] = "Hijri",
        ["Enum.CalendarType.Gregorian"] = "Gregorian",
        ["Enum.PrayerTimesService.Local"] = "Offline (Local Calculation)",
        ["Enum.PrayerTimesService.AlAdhan"] = "Al-Adhan API",
        ["Enum.PrayerTimesService.SalahHour"] = "Salah Hour API",
        ["Enum.PrayerTimesService.QCH"] = "Qatar Calendar House",
        ["Enum.PrayerTimesService.WaktuSolat"] = "Waktu Solat (Malaysia)",
        ["Enum.School.Standard"] = "Standard (Shafi, Hanbali, Maliki)",
        ["Enum.School.Hanafi"] = "Hanafi",
        ["Enum.HighLatitudeMethod.Default"] = "Service Default",
        ["Enum.HighLatitudeMethod.MiddleOfTheNight"] = "Middle of the Night",
        ["Enum.HighLatitudeMethod.OneSeventh"] = "One Seventh",
        ["Enum.HighLatitudeMethod.AngleBased"] = "Angle Based",
        ["Enum.AdhanSound.None"] = "None (Silent)",
        ["Enum.AdhanSound.NasserAlQatami"] = "Sheikh Nasser Al-Qatami",
        ["Enum.AdhanSound.AbdulMajeedAlSuraihi"] = "Abdul Majeed Al-Suraihi",
        ["Enum.AdhanSound.AllahuAkbar"] = "Allahu Akbar (short)",
        ["Enum.AdhanSound.AllahuAkbarDouble"] = "Allahu Akbar (double)",
        ["Enum.AdhanSound.AllahuAkbarDouble1"] = "Allahu Akbar (double 1)",
        ["Enum.AdhanSound.AllahuAkbarDouble2"] = "Allahu Akbar (double 2)",
        ["Enum.AdhanSound.AllahuAkbarDouble3"] = "Allahu Akbar (double 3)",
        ["Enum.AdhanSound.Custom"] = "Custom File...",

        // Built-in notification sounds
        ["Sound.CustomFile"] = "Custom file...",
        ["Sound.QadQamatisSalah"] = "Qad Qamatis-Salah",
        ["Sound.BirdsChirping"] = "Birds Chirping",
        ["Sound.BirdsTrees"] = "Birds in the Trees",
        ["Sound.BirdsJungle"] = "Jungle Birds",
        ["Sound.BellPromise"] = "Bell of Promise",
        ["Sound.Bell"] = "Notification Bell",
        ["Sound.FluteMelody"] = "Flute Melody",
        ["Sound.SoftFlute"] = "Soft Flute",
        ["Sound.UpliftingFlute"] = "Uplifting Flute",
        ["Sound.GentleFlute"] = "Gentle Flute",
        ["Sound.RisingHarp"] = "Rising Harp",
        ["Sound.MusicBox"] = "Music Box",
        ["Sound.GreetingChime"] = "Greeting Chime",

        // Sound test feedback
        ["Rem.SoundStatus.Playing"] = "Playing test sound…",
        ["Rem.SoundStatus.Stopped"] = "Stopped.",
        ["Rem.SoundStatus.FileNotFound"] = "Sound file not found: {0}",
        ["Rem.SoundStatus.FileMissing"] = "Choose a custom file first.",
        ["Rem.SoundStatus.None"] = "Adhan sound is set to None (silent).",
        ["Gen.Time24"] = "24-hour (16:05)",
        ["Gen.Time12"] = "12-hour (04:05 PM)",
        ["Gen.Time12Short"] = "12-hour short (4:05 PM)",

        // Tray & Pill
        ["Tray.Open"] = "Open Prayer Times",
        ["Tray.ShowPill"] = "Show Mini-Pill",
        ["Tray.HidePill"] = "Hide Mini-Pill",
        ["Tray.ResetPos"] = "Reset Pill Position",
        ["Tray.Dismiss"] = "Dismiss / Stop Sound",
        ["Pill.In"] = "In",
        ["Pill.Iqamah"] = "Iqamah",
        ["Pill.Loading"] = "Loading...",
        ["Pill.Setup"] = "Setup",

        // Updates
        ["Tray.CheckUpdates"] = "Check for Updates...",
        ["Tray.CheckingUpdates"] = "Checking for updates...",
        ["Tray.UpdateReady"] = "Update ready — click to install",
        ["Update.Title"] = "Simple Salat Reminder Update",
        ["Update.UpToDate"] = "You are running the latest version.",
        ["Update.Ready"] = "Version {0} is ready. Click to install and restart now — or it will be installed the next time you exit the app.",
        ["Update.Failed"] = "Update check failed: {0}",
        ["Update.Checking"] = "Checking for updates...",
        ["Update.AlreadyChecking"] = "An update check is already running. Please wait a moment.",
        ["Update.NotInstalled"] = "Updates are only available for the installed version of the app.",

        // Flyout
        ["Flyout.Next"] = "Next",
        ["Flyout.IqamahHeader"] = "Iqamah",
        ["Flyout.AdhanHeader"] = "Adhan",
        ["Flyout.PrayerHeader"] = "Prayer",
        ["Flyout.AdhanAt"] = "Adhan at {0} • in {1}",
        ["Flyout.IqamahIn"] = "Iqamah in {0} (at {1})",
        ["Flyout.Refreshing"] = "Refreshing prayer times...",
        ["Flyout.NoSchedule"] = "No schedule loaded",
        ["Flyout.ConfigureHint"] = "Open Settings to configure location.",

        // Settings Tabs
        ["Tab.General"] = "General",
        ["Tab.Location"] = "Location & Calculation",
        ["Tab.Reminders"] = "Reminders & Iqamah",
        ["Tab.Appearance"] = "Fixed View & Appearance",

        // Tab 1
        ["Gen.Header"] = "General",
        ["Gen.Language"] = "Language",
        ["Gen.TimeFormat"] = "Time Format",
        ["Gen.TimeAuto"] = "System Default",
        ["Gen.Calendar"] = "Hijri Calendar / Offset",
        ["Gen.AdjustDays"] = "Adjustment (days):",
        ["Gen.Startup"] = "Launch automatically on Windows startup",
        ["Gen.Version"] = "Version",

        // Data-fetch errors
        ["Error.Offline"] = "You appear to be offline. Check your internet connection, then press Refresh to try again.",
        ["Error.ServiceDown"] = "The prayer-times service is temporarily unavailable. You can keep using the last cached times, or open Settings → Prayer Times Service and choose another provider (for example, Offline / Local Calculation).",
        ["Error.Generic"] = "Could not load prayer times. Check your internet connection, or open Settings → Prayer Times Service to choose another provider.",
        ["Svc.Header"] = "Prayer Times Service",
        ["Svc.Provider"] = "Service Provider",
        ["Svc.QchCity"] = "QCH City",
        ["Svc.Method"] = "Calculation Method",
        ["Svc.School"] = "Juristic School (Asr)",
        ["Svc.HighLat"] = "High Latitude Rule",
        ["Loc.Header"] = "Location",
        ["Loc.AutoDetect"] = "Auto-Detect My Location",
        ["Loc.Detecting"] = "Detecting...",
        ["Loc.SearchHint"] = "Search your city (e.g. Riyadh, Cairo, London)...",
        ["Loc.SearchBtn"] = "Search City",
        ["Loc.Searching"] = "Searching...",
        ["Loc.Country"] = "Country",
        ["Loc.City"] = "City",
        ["Loc.AdvancedCoords"] = "Advanced: Edit coordinates manually",
        ["Loc.Latitude"] = "Latitude",
        ["Loc.Longitude"] = "Longitude",

        // Tab 2
        ["Rem.PreAdhanHeader"] = "1. Pre-Adhan Reminder (Before Prayer)",
        ["Rem.DefaultMin"] = "Default Minutes Before",
        ["Rem.Sound"] = "Reminder Sound",
        ["Rem.PlaySound"] = "Play sound",
        ["Rem.LoopSound"] = "Loop sound until dismissed",
        ["Rem.ShowToast"] = "Show Windows toast notification",
        ["Rem.AdhanHeader"] = "2. At Adhan",
        ["Rem.AdhanVoice"] = "Adhan Voice",
        ["Rem.CustomStd"] = "Custom Standard File",
        ["Rem.CustomFajr"] = "Custom Fajr File",
        ["Rem.AdhanToast"] = "Show Windows toast notification when Adhan enters",
        ["Rem.IqamahHeader"] = "3. Iqamah (الإقامة بعد الصلاة)",
        ["Rem.EnableIqamah"] = "Enable Iqamah countdown & reminders after Adhan",
        ["Rem.PreIqamahMin"] = "Pre-Iqamah Warning (min)",
        ["Rem.PreIqamahSound"] = "Play sound before Iqamah",
        ["Rem.IqamahSoundFile"] = "Iqamah Sound",
        ["Rem.PlayAtIqamah"] = "Play at Iqamah",
        ["Rem.IqamahToast"] = "Show Windows toast notifications for Pre-Iqamah & Iqamah",
        ["Rem.PerPrayerHeader"] = "Per-Prayer Iqamah & Reminder Customization",
        ["Col.Prayer"] = "Prayer",
        ["Col.Adjust"] = "Adjust (m)",
        ["Col.GlobalPre"] = "Global Pre",
        ["Col.PreAdhan"] = "Pre-Adhan (m)",
        ["Col.IqamahOn"] = "Iqamah On",
        ["Col.Iqamah"] = "Iqamah (m)",
        ["Col.GlobalPreIq"] = "Global Pre-Iq",
        ["Col.PreIq"] = "Pre-Iq (m)",

        // Tab 3
        ["App.ModeHeader"] = "Fixed View Mode",
        ["App.DisplayMode"] = "Display Mode",
        ["App.PillLayout"] = "Mini-Pill Layout",
        ["App.Anchor"] = "Anchor Position",
        ["App.ResetAnchor"] = "Reset to Bottom-Right",
        ["App.AutoHide"] = "Auto-hide Mini-Pill when another app is fullscreen",
        ["App.VisibleHeader"] = "Visible Elements on Mini-Pill",
        ["App.ShowName"] = "Prayer Name",
        ["App.ShowTime"] = "Prayer Clock Time",
        ["App.ShowCountdown"] = "Countdown",
        ["App.ShowSeconds"] = "Show Seconds",
        ["App.ShowIqamahBadge"] = "Show 'Iqamah' Label",
        ["App.StyleHeader"] = "Theme, Sizing & Alert Colors",
        ["App.Theme"] = "Theme",
        ["App.FontSize"] = "Font Size",
        ["App.Opacity"] = "Opacity",
        ["App.Radius"] = "Corner Radius",
        ["App.PreAdhanColor"] = "Pre-Adhan Color",
        ["App.IqamahColor"] = "Iqamah Color",
        ["App.PreIqamahColor"] = "Pre-Iqamah Color",
        ["App.SwatchTooltip"] = "Click to choose a color",
        ["App.ResetColors"] = "Reset colors to defaults",

        // Calculation Methods
        ["Method.ALGERIA"] = "Algerian Minister of Religious Affairs and Wakfs",
        ["Method.DUBAI"] = "Dubai",
        ["Method.EGYPT"] = "Egyptian General Authority of Survey",
        ["Method.FRANCE"] = "Union Des Organisations Islamiques De France",
        ["Method.GERMANY"] = "Germany",
        ["Method.GULF"] = "Gulf Region",
        ["Method.ISNA"] = "Islamic Society of North America (ISNA)",
        ["Method.JAKIM"] = "Jabatan Kemajuan Islam Malaysia (JAKIM)",
        ["Method.JORDAN"] = "Ministry of Awqaf, Islamic Affairs and Holy Places, Jordan",
        ["Method.KARACHI"] = "University of Islamic Sciences, Karachi",
        ["Method.KEMENAG"] = "Kementerian Agama Republik Indonesia",
        ["Method.KUWAIT"] = "Kuwait",
        ["Method.MAKKAH"] = "Umm Al-Qura University, Makkah",
        ["Method.MOROCCO"] = "Morocco",
        ["Method.MWL"] = "Muslim World League",
        ["Method.PORTUGAL"] = "Comunidade Islamica de Lisboa",
        ["Method.QATAR"] = "Qatar",
        ["Method.RUSSIA"] = "Spiritual Administration of Muslims of Russia",
        ["Method.SINGAPORE"] = "Majlis Ugama Islam Singapura, Singapore",
        ["Method.TUNISIA"] = "Tunisia",
        ["Method.TURKEY"] = "Diyanet İşleri Başkanlığı, Turkey",
    };

    public static string Get(string key, string? langOverride = null)
    {
        var lang = langOverride ?? LocaleManager.Default.Current;
        if (string.Equals(lang, "ar", StringComparison.OrdinalIgnoreCase) && Ar.TryGetValue(key, out var arVal))
        {
            return arVal;
        }
        return En.TryGetValue(key, out var enVal) ? enVal : key;
    }

    public static bool IsRtl(string? langOverride = null)
    {
        var lang = langOverride ?? LocaleManager.Default.Current;
        return lang is "ar" or "ku";
    }
}
