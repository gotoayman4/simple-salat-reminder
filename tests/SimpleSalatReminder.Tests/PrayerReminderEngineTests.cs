using AwqatSalaat.Data;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using Xunit;

namespace SimpleSalatReminder.Tests;

public class PrayerReminderEngineTests
{
    private static Dictionary<DateTime, PrayerTimes> CreateSampleSchedule(DateTime date)
    {
        var day1 = new PrayerTimes(new Dictionary<string, DateTime>
        {
            [nameof(PrayerTimes.Fajr)] = date.AddHours(5),
            [nameof(PrayerTimes.Shuruq)] = date.AddHours(6).AddMinutes(20),
            [nameof(PrayerTimes.Dhuhr)] = date.AddHours(12).AddMinutes(15),
            [nameof(PrayerTimes.Asr)] = date.AddHours(15).AddMinutes(30),
            [nameof(PrayerTimes.Maghrib)] = date.AddHours(18).AddMinutes(5),
            [nameof(PrayerTimes.Isha)] = date.AddHours(19).AddMinutes(30),
        });

        var next = date.AddDays(1);
        var day2 = new PrayerTimes(new Dictionary<string, DateTime>
        {
            [nameof(PrayerTimes.Fajr)] = next.AddHours(5).AddMinutes(1),
            [nameof(PrayerTimes.Shuruq)] = next.AddHours(6).AddMinutes(21),
            [nameof(PrayerTimes.Dhuhr)] = next.AddHours(12).AddMinutes(15),
            [nameof(PrayerTimes.Asr)] = next.AddHours(15).AddMinutes(30),
            [nameof(PrayerTimes.Maghrib)] = next.AddHours(18).AddMinutes(4),
            [nameof(PrayerTimes.Isha)] = next.AddHours(19).AddMinutes(29),
        });

        return new Dictionary<DateTime, PrayerTimes>
        {
            [date] = day1,
            [next] = day2
        };
    }

    [Fact]
    public void FullLifecycle_PreAdhan_Adhan_PreIqamah_Iqamah_AdvancesWithPerPrayerOffsets()
    {
        var day = new DateTime(2026, 11, 28);
        var settings = new AppSettings
        {
            GlobalPreAdhanMinutes = 10,
            EnableIqamah = true,
            GlobalPreIqamahMinutes = 2
        };
        settings.GetPrayer(nameof(PrayerTimes.Fajr)).IqamahMinutesAfterAdhan = 25;
        settings.GetPrayer(nameof(PrayerTimes.Dhuhr)).IqamahMinutesAfterAdhan = 15;

        var engine = new PrayerReminderEngine(settings);
        engine.SetSchedule(CreateSampleSchedule(day));

        var events = new List<string>();
        engine.PreAdhanStarted += p => events.Add($"PreAdhan:{p.Key}");
        engine.AdhanReached += p => events.Add($"Adhan:{p.Key}");
        engine.PreIqamahStarted += p => events.Add($"PreIqamah:{p.Key}");
        engine.IqamahReached += p => events.Add($"Iqamah:{p.Key}");

        // 04:45 -> Upcoming Fajr
        var (s1, _) = engine.Evaluate(day.AddHours(4).AddMinutes(45));
        Assert.Equal(ReminderPhase.Upcoming, s1.Phase);
        Assert.Equal(nameof(PrayerTimes.Fajr), s1.ActivePrayer?.Key);

        // 04:52 -> PreAdhan Fajr (within 10m)
        var (s2, _) = engine.Evaluate(day.AddHours(4).AddMinutes(52));
        Assert.Equal(ReminderPhase.PreAdhan, s2.Phase);
        Assert.Contains("PreAdhan:Fajr", events);

        // 05:00 -> Adhan Fajr -> WaitingForIqamah (25m countdown)
        var (s3, _) = engine.Evaluate(day.AddHours(5));
        Assert.Equal(ReminderPhase.WaitingForIqamah, s3.Phase);
        Assert.Equal(TimeSpan.FromMinutes(25), s3.Countdown);
        Assert.Contains("Adhan:Fajr", events);

        // 05:23:30 -> PreIqamah Fajr (1.5m left <= 2m)
        var (s4, _) = engine.Evaluate(day.AddHours(5).AddMinutes(23).AddSeconds(30));
        Assert.Equal(ReminderPhase.PreIqamah, s4.Phase);
        Assert.Contains("PreIqamah:Fajr", events);

        // 05:25:01 -> Iqamah Fajr reached -> advances to Shuruq
        var (s5, _) = engine.Evaluate(day.AddHours(5).AddMinutes(25).AddSeconds(1));
        Assert.Contains("Iqamah:Fajr", events);
        Assert.Equal(nameof(PrayerTimes.Shuruq), s5.ActivePrayer?.Key);
    }

    [Fact]
    public void AfterIshaIqamah_RollsOverToNextDayFajr()
    {
        var day = new DateTime(2026, 11, 28);
        var settings = new AppSettings { EnableIqamah = true };
        settings.GetPrayer(nameof(PrayerTimes.Isha)).IqamahMinutesAfterAdhan = 15;

        var engine = new PrayerReminderEngine(settings);
        engine.SetSchedule(CreateSampleSchedule(day));

        // 19:40 -> still in Isha Iqamah (19:30 + 15m = 19:45)
        var (during, _) = engine.Evaluate(day.AddHours(19).AddMinutes(40), raiseEvents: false);
        Assert.Equal(day, during.DisplayedDate);
        Assert.Equal(nameof(PrayerTimes.Isha), during.ActivePrayer?.Key);

        // 19:46 -> rolled over to next day Fajr
        var (after, _) = engine.Evaluate(day.AddHours(19).AddMinutes(46), raiseEvents: false);
        Assert.Equal(day.AddDays(1), after.DisplayedDate);
        Assert.Equal(nameof(PrayerTimes.Fajr), after.ActivePrayer?.Key);
    }

    [Fact]
    public void DismissPreAdhan_StillFiresAdhanWhenTimeArrives()
    {
        var day = new DateTime(2026, 11, 28);
        var settings = new AppSettings { GlobalPreAdhanMinutes = 10, EnableIqamah = true };
        var engine = new PrayerReminderEngine(settings);
        engine.SetSchedule(CreateSampleSchedule(day));

        var adhanFired = false;
        engine.AdhanReached += _ => adhanFired = true;

        var (pre, _) = engine.Evaluate(day.AddHours(12).AddMinutes(10));
        Assert.Equal(ReminderPhase.PreAdhan, pre.Phase);

        engine.DismissActiveAlert(pre);
        var (dismissed, _) = engine.Evaluate(day.AddHours(12).AddMinutes(11));
        Assert.Equal(ReminderPhase.Upcoming, dismissed.Phase);

        var (atAdhan, _) = engine.Evaluate(day.AddHours(12).AddMinutes(15));
        Assert.True(adhanFired);
        Assert.Equal(ReminderPhase.WaitingForIqamah, atAdhan.Phase);
    }

    [Fact]
    public void TimeJump_SuppressesStaleAudioEvents()
    {
        var day = new DateTime(2026, 11, 28);
        var settings = new AppSettings { GlobalPreAdhanMinutes = 10, EnableIqamah = true };
        var engine = new PrayerReminderEngine(settings);
        engine.SetSchedule(CreateSampleSchedule(day));

        var events = new List<string>();
        engine.AdhanReached += p => events.Add(p.Key);

        engine.Evaluate(day.AddHours(11).AddMinutes(0));
        // Simulate PC waking up 1 hour 16 minutes later (past Dhuhr Adhan)
        var (afterWake, _) = engine.Evaluate(day.AddHours(12).AddMinutes(16));

        Assert.Empty(events);
        Assert.Equal(nameof(PrayerTimes.Dhuhr), afterWake.ActivePrayer?.Key);
        Assert.Equal(ReminderPhase.WaitingForIqamah, afterWake.Phase);
    }

    [Fact]
    public void DefaultIqamahOffsets_Are20MinutesForDhuhrAsrIsha()
    {
        var settings = new AppSettings();
        Assert.Equal(25, settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Fajr)));
        Assert.Equal(0, settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Shuruq)));
        Assert.Equal(20, settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Dhuhr)));
        Assert.Equal(20, settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Asr)));
        Assert.Equal(10, settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Maghrib)));
        Assert.Equal(20, settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Isha)));
    }
}
