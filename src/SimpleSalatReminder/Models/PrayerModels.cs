using AwqatSalaat.Data;
using AwqatSalaat.Helpers;

namespace SimpleSalatReminder.Models;

public enum ReminderPhase
{
    Upcoming,
    PreAdhan,
    WaitingForIqamah,
    PreIqamah,
    AtIqamah
}

public class PrayerScheduleItem
{
    public string Key { get; init; } = string.Empty;
    public bool IsShuruq => Key == nameof(PrayerTimes.Shuruq);
    public string DisplayName => LocaleManager.Default.Get($"Data.Salaat.{Key}");
    public DateTime AdhanTime { get; set; }
    public DateTime? IqamahTime { get; set; }
    public int IqamahOffsetMinutes { get; set; }
    public bool IsActive { get; set; }
    public bool IsPassed { get; set; }
    public bool IsVisible { get; set; } = true;
}

public class ReminderSnapshot
{
    public DateTime Timestamp { get; init; }
    public DateTime DisplayedDate { get; init; }
    public PrayerScheduleItem? ActivePrayer { get; init; }
    public ReminderPhase Phase { get; init; }
    public TimeSpan Countdown { get; init; }
    public TimeSpan? ElapsedSinceAdhan { get; init; }
    public bool IsAlertActive => Phase is ReminderPhase.PreAdhan or ReminderPhase.WaitingForIqamah or ReminderPhase.PreIqamah;
    public bool IsIqamahPhase => Phase is ReminderPhase.WaitingForIqamah or ReminderPhase.PreIqamah or ReminderPhase.AtIqamah;
}
