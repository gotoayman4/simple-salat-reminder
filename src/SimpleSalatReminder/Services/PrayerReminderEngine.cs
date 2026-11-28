using AwqatSalaat.Data;
using SimpleSalatReminder.Models;

namespace SimpleSalatReminder.Services;

public sealed class PrayerReminderEngine
{
    private AppSettings _settings;
    private Dictionary<DateTime, PrayerTimes> _schedule = new();

    private string? _lastPreAdhanKey;
    private string? _lastAdhanKey;
    private string? _lastPreIqamahKey;
    private string? _lastIqamahKey;
    private string? _dismissedKey;
    private ReminderPhase? _dismissedPhase;

    public event Action<PrayerScheduleItem>? PreAdhanStarted;
    public event Action<PrayerScheduleItem>? AdhanReached;
    public event Action<PrayerScheduleItem>? PreIqamahStarted;
    public event Action<PrayerScheduleItem>? IqamahReached;

    public PrayerReminderEngine(AppSettings settings)
    {
        _settings = settings;
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
        ResetAlertTracking();
    }

    public void SetSchedule(Dictionary<DateTime, PrayerTimes> timesByDate)
    {
        _schedule = timesByDate ?? new Dictionary<DateTime, PrayerTimes>();
    }

    public void DismissActiveAlert(ReminderSnapshot current)
    {
        if (current.ActivePrayer is null) return;
        _dismissedKey = GetOccurrenceId(current.ActivePrayer);
        _dismissedPhase = current.Phase;
    }

    public void ResetAlertTracking()
    {
        _lastPreAdhanKey = null;
        _lastAdhanKey = null;
        _lastPreIqamahKey = null;
        _lastIqamahKey = null;
        _dismissedKey = null;
        _dismissedPhase = null;
    }

    public (ReminderSnapshot Snapshot, IReadOnlyList<PrayerScheduleItem> DayItems) Evaluate(DateTime now, bool raiseEvents = true)
    {
        var dayDate = DetermineDisplayedDate(now);
        var items = BuildDayItems(dayDate, now);

        if (items.Count == 0)
        {
            return (new ReminderSnapshot
            {
                Timestamp = now,
                DisplayedDate = dayDate,
                Phase = ReminderPhase.Upcoming,
                Countdown = TimeSpan.Zero
            }, items);
        }

        PrayerScheduleItem? active = null;
        ReminderPhase phase = ReminderPhase.Upcoming;
        TimeSpan countdown = TimeSpan.Zero;
        TimeSpan? elapsed = null;

        foreach (var item in items)
        {
            if (item.IsShuruq && !item.IsVisible)
                continue;

            var preAdhanMin = _settings.EffectivePreAdhanMinutes(item.Key);
            var iqamahMin = _settings.EffectiveIqamahMinutes(item.Key);
            var preIqamahMin = _settings.EffectivePreIqamahMinutes(item.Key);

            var adhan = item.AdhanTime;
            var iqamahEnd = item.IqamahTime ?? adhan;

            if (now < adhan)
            {
                // If Shuruq is visible, display it if it's next; otherwise skip Shuruq for alerts
                active = item;
                countdown = adhan - now;
                var isDismissed = IsDismissed(item, ReminderPhase.PreAdhan);

                if (!item.IsShuruq && preAdhanMin > 0 && countdown.TotalMinutes <= preAdhanMin && !isDismissed)
                {
                    phase = ReminderPhase.PreAdhan;
                    if (raiseEvents)
                    {
                        var occ = GetOccurrenceId(item);
                        if (_lastPreAdhanKey != occ)
                        {
                            _lastPreAdhanKey = occ;
                            PreAdhanStarted?.Invoke(item);
                        }
                    }
                }
                else
                {
                    phase = ReminderPhase.Upcoming;
                }
                break;
            }

            // We are >= adhan
            if (!item.IsShuruq && iqamahMin > 0 && now < iqamahEnd)
            {
                active = item;
                countdown = iqamahEnd - now;
                elapsed = now - adhan;

                var occ = GetOccurrenceId(item);
                if (raiseEvents && (now - adhan) < TimeSpan.FromMinutes(1) && _lastAdhanKey != occ)
                {
                    _lastAdhanKey = occ;
                    AdhanReached?.Invoke(item);
                }

                var isPreIqamahDismissed = IsDismissed(item, ReminderPhase.PreIqamah);
                var isWaitingDismissed = IsDismissed(item, ReminderPhase.WaitingForIqamah);

                if (preIqamahMin > 0 && countdown.TotalMinutes <= preIqamahMin && !isPreIqamahDismissed)
                {
                    phase = ReminderPhase.PreIqamah;
                    if (raiseEvents && _lastPreIqamahKey != occ)
                    {
                        _lastPreIqamahKey = occ;
                        PreIqamahStarted?.Invoke(item);
                    }
                }
                else if (!isWaitingDismissed)
                {
                    phase = ReminderPhase.WaitingForIqamah;
                }
                else
                {
                    // Alert dismissed while waiting for iqamah; still show waiting countdown quietly
                    phase = ReminderPhase.WaitingForIqamah;
                }
                break;
            }

            // Just crossed Adhan (with iqamah disabled) or crossed Iqamah
            if (!item.IsShuruq)
            {
                var occ = GetOccurrenceId(item);
                if (raiseEvents && (now - adhan) < TimeSpan.FromMinutes(1) && _lastAdhanKey != occ)
                {
                    _lastAdhanKey = occ;
                    AdhanReached?.Invoke(item);
                }

                if (iqamahMin > 0 && raiseEvents && (now - iqamahEnd) < TimeSpan.FromMinutes(1) && _lastIqamahKey != occ)
                {
                    _lastIqamahKey = occ;
                    IqamahReached?.Invoke(item);
                }
            }
        }

        if (active is not null)
        {
            active.IsActive = true;
        }

        foreach (var item in items)
        {
            item.IsPassed = active is null || (item != active && item.AdhanTime < active.AdhanTime);
        }

        var snapshot = new ReminderSnapshot
        {
            Timestamp = now,
            DisplayedDate = dayDate,
            ActivePrayer = active,
            Phase = phase,
            Countdown = countdown < TimeSpan.Zero ? TimeSpan.Zero : countdown,
            ElapsedSinceAdhan = elapsed
        };

        return (snapshot, items);
    }

    private DateTime DetermineDisplayedDate(DateTime now)
    {
        var today = now.Date;
        if (!_schedule.TryGetValue(today, out var todayTimes))
        {
            return _schedule.ContainsKey(today.AddDays(1)) ? today.AddDays(1) : today;
        }

        var ishaAdj = _settings.GetPrayer(nameof(PrayerTimes.Isha)).TimeAdjustmentMinutes;
        var ishaIqamah = _settings.EffectiveIqamahMinutes(nameof(PrayerTimes.Isha));
        var ishaTime = todayTimes.Isha.AddMinutes(ishaAdj + ishaIqamah);

        if (now >= ishaTime && _schedule.ContainsKey(today.AddDays(1)))
        {
            return today.AddDays(1);
        }

        return today;
    }

    private List<PrayerScheduleItem> BuildDayItems(DateTime date, DateTime now)
    {
        var list = new List<PrayerScheduleItem>(6);
        if (!_schedule.TryGetValue(date, out var dayTimes))
            return list;

        var map = dayTimes.ToDictionary(kv => kv.Key, kv => kv.Value);
        foreach (var key in AppSettings.OrderedPrayerKeys)
        {
            if (!map.TryGetValue(key, out var rawTime))
                continue;

            var cfg = _settings.GetPrayer(key);
            var adhan = rawTime.AddMinutes(cfg.TimeAdjustmentMinutes);
            var iqamahMin = _settings.EffectiveIqamahMinutes(key);

            list.Add(new PrayerScheduleItem
            {
                Key = key,
                AdhanTime = adhan,
                IqamahOffsetMinutes = iqamahMin,
                IqamahTime = iqamahMin > 0 ? adhan.AddMinutes(iqamahMin) : null,
                IsVisible = cfg.ShowInList || key != nameof(PrayerTimes.Shuruq)
            });
        }

        return list;
    }

    private bool IsDismissed(PrayerScheduleItem item, ReminderPhase phase)
        => _dismissedKey == GetOccurrenceId(item) && _dismissedPhase == phase;

    private static string GetOccurrenceId(PrayerScheduleItem item)
        => $"{item.Key}_{item.AdhanTime:yyyyMMddHHmm}";
}
