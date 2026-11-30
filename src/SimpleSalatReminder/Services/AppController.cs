using AwqatSalaat.Data;
using AwqatSalaat.Extensions;
using AwqatSalaat.Helpers;
using AwqatSalaat.Services.AlAdhan;
using AwqatSalaat.Services.QCH;
using AwqatSalaat.Services.SalahHour;
using AwqatSalaat.Services.WaktuSolat;
using SimpleSalatReminder.Models;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Threading;

namespace SimpleSalatReminder.Services;

public sealed class AppController : IDisposable
{
    private readonly PrayerDataService _dataService = new();
    private readonly DispatcherTimer _timer = new();
    private DateTime _lastLoadedDate = DateTime.MinValue;

    public AppSettings Settings { get; private set; }
    public PrayerReminderEngine Engine { get; }
    public AudioService Audio { get; } = new();
    public ReminderSnapshot CurrentSnapshot { get; private set; } = new();
    public IReadOnlyList<PrayerScheduleItem> DayItems { get; private set; } = Array.Empty<PrayerScheduleItem>();
    public bool IsRefreshing { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string LocationLabel { get; private set; } = string.Empty;

    public event Action? StateUpdated;
    public event Action? SettingsApplied;

    public AppController()
    {
        Settings = SettingsStore.Load();
        SettingsStore.SyncToCommonSettings(Settings);
        Engine = new PrayerReminderEngine(Settings);

        Engine.PreAdhanStarted += OnPreAdhanStarted;
        Engine.AdhanReached += OnAdhanReached;
        Engine.PreIqamahStarted += OnPreIqamahStarted;
        Engine.IqamahReached += OnIqamahReached;

        ToastService.StopSoundRequested += () => Audio.Stop();
        ToastService.DismissRequested += DismissActiveAlert;

        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (_, _) => Tick();
    }

    public async Task StartAsync()
    {
        ToastService.Init();

        // Load offline cache immediately if available
        var cached = SettingsStore.LoadCache();
        if (cached?.Times?.Count > 0)
        {
            EnsureNextDayFallback(cached.Times, DateTime.Now.Date);
            Engine.SetSchedule(cached.Times);
            UpdateLocationLabel(cached.Location);
            EvaluateNow(raiseEvents: false);
        }

        _timer.Start();

        if (!Settings.IsConfigured)
        {
            await TryAutoDetectInitialLocationAsync();
        }

        await RefreshAsync();
    }

    private async Task TryAutoDetectInitialLocationAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var detected = await LocationLookupService.AutoDetectAsync(cts.Token);
            if (detected is null) return;

            if (!string.IsNullOrWhiteSpace(detected.CountryCode))
            {
                Settings.CountryCode = detected.CountryCode;
                Settings.CalculationMethodId = LocationLookupService.SuggestMethodForCountry(detected.CountryCode);
                if (!string.Equals(detected.CountryCode, "QA", StringComparison.OrdinalIgnoreCase)
                    && Settings.Service == PrayerTimesService.QCH)
                {
                    Settings.Service = PrayerTimesService.Local;
                }
            }

            if (!string.IsNullOrWhiteSpace(detected.City))
            {
                Settings.City = detected.City;
            }

            Settings.Latitude = detected.Latitude;
            Settings.Longitude = detected.Longitude;
        }
        catch
        {
            // Keep default Doha / QCH fallback if auto-detect times out or fails
        }
    }

    public async Task RefreshAsync()
    {
        if (IsRefreshing) return;

        try
        {
            IsRefreshing = true;
            ErrorMessage = null;
            StateUpdated?.Invoke();

            var now = DateTime.Now;
            _lastLoadedDate = now.Date;

            var data = await _dataService.FetchMonthAsync(Settings, now.Date);
            if (data.Times is { Count: > 0 })
            {
                var tomorrow = now.Date.AddDays(1);

                // On the last day of the month, monthly providers don't yet include tomorrow;
                // fetch next month's schedule so post-Isha countdown transitions to tomorrow's Fajr.
                if (!data.Times.ContainsKey(tomorrow) && Settings.Service != PrayerTimesService.QCH)
                {
                    try
                    {
                        var nextMonthData = await _dataService.FetchMonthAsync(Settings, tomorrow);
                        if (nextMonthData.Times is { Count: > 0 })
                        {
                            foreach (var kv in nextMonthData.Times)
                            {
                                data.Times[kv.Key] = kv.Value;
                            }
                        }
                    }
                    catch
                    {
                        // Keep today's schedule and fall back to recycling today's times below.
                    }
                }

                // QCH only returns today's times (until midnight rollover); recycle today's
                // times for tomorrow so the post-Isha countdown shows tomorrow's Fajr.
                EnsureNextDayFallback(data.Times, now.Date);

                Engine.SetSchedule(data.Times);
                UpdateLocationLabel(data.Location);
                EvaluateNow(raiseEvents: false);
            }
            else
            {
                // A provider answered but returned nothing usable (or Local produced nothing).
                ErrorMessage = Settings.Service != PrayerTimesService.Local
                    ? (IsNetworkAvailable() ? Get("Error.ServiceDown") : Get("Error.Offline"))
                    : Get("Error.Generic");
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ClassifyError(ex);
        }
        finally
        {
            IsRefreshing = false;
            StateUpdated?.Invoke();
        }
    }

    public async Task ApplySettingsAsync(AppSettings updated, bool serviceChanged)
    {
        Settings = updated;
        Settings.IsConfigured = true;
        SettingsStore.Save(Settings);
        SettingsStore.SyncToCommonSettings(Settings);
        StartupService.SetLaunchOnStartup(Settings.LaunchOnWindowsStartup);
        UpdateLocationLabel(null);

        // Rebind engine settings reference
        Engine.UpdateSettings(Settings);
        SettingsApplied?.Invoke();

        if (serviceChanged)
        {
            await RefreshAsync();
        }
        else
        {
            EvaluateNow(raiseEvents: false);
        }
    }

    public void DismissActiveAlert()
    {
        Audio.Stop();
        Engine.DismissActiveAlert(CurrentSnapshot);
        EvaluateNow(raiseEvents: false);
    }

    internal static void EnsureNextDayFallback(Dictionary<DateTime, PrayerTimes> times, DateTime today)
    {
        var tomorrow = today.AddDays(1);
        if (!times.ContainsKey(tomorrow) && times.TryGetValue(today, out var todayTimes))
        {
            var nextDay = new PrayerTimes(todayTimes);
            nextDay.Adjust(tomorrow);
            times[tomorrow] = nextDay;
        }
    }

    private static bool IsNetworkAvailable() => NetworkInterface.GetIsNetworkAvailable();

    /// <summary>
    /// Maps a fetch failure to a localized, actionable message. Distinguishes the
    /// user being offline from the prayer-times provider being unavailable, and
    /// points the user to the provider setting instead of surfacing raw English
    /// exception text.
    /// </summary>
    private static string ClassifyError(Exception ex)
    {
        if (!IsNetworkAvailable()) return Get("Error.Offline");

        // Provider APIs rejected/returned no data ("No result", invalid payload…)
        if (ex is QchException or SalahHourApiException or WaktuSolatApiException or AlAdhanApiException)
            return Get("Error.ServiceDown");

        // HTTP 5xx = the provider itself is failing; 4xx = request/location problem.
        if (ex is HttpRequestException { StatusCode: not null } http)
            return (int)http.StatusCode >= 500 ? Get("Error.ServiceDown") : Get("Error.Generic");

        // DNS/socket failures with the NIC up — treat as a connection problem.
        if (ex is SocketException || ex.InnerException is SocketException)
            return Get("Error.Offline");

        // Timeouts and anything else could be either side; generic guidance covers both.
        return Get("Error.Generic");
    }

    private static string Get(string key) => LocalizationService.Get(key);

    private void Tick()
    {
        var today = DateTime.Now.Date;
        if (_lastLoadedDate != DateTime.MinValue && today != _lastLoadedDate)
        {
            _ = RefreshAsync();
        }

        EvaluateNow(raiseEvents: true);
    }

    private void EvaluateNow(bool raiseEvents)
    {
        var (snapshot, items) = Engine.Evaluate(DateTime.Now, raiseEvents);
        CurrentSnapshot = snapshot;
        DayItems = items;
        StateUpdated?.Invoke();
    }

    private void OnPreAdhanStarted(PrayerScheduleItem item)
    {
        var played = false;
        if (Settings.EnablePreAdhanSound)
        {
            played = Audio.Play(Settings.PreAdhanSoundFile, "pre_adhan", Settings.RepeatPreAdhanSound);
        }

        if (Settings.EnablePreAdhanToast)
        {
            var min = Settings.EffectivePreAdhanMinutes(item.Key);
            ToastService.Show(
                $"{item.DisplayName} in {min} min",
                $"Adhan at {item.AdhanTime:t}",
                showStopSoundButton: played);
        }
    }

    private void OnAdhanReached(PrayerScheduleItem item)
    {
        var file = ResolveAdhanFile(item.Key);
        var played = Audio.Play(file, "adhan", loop: false);

        if (Settings.EnableAdhanToast)
        {
            var iqamahNote = item.IqamahTime.HasValue
                ? $"Iqamah at {item.IqamahTime.Value:t} ({item.IqamahOffsetMinutes} min)"
                : $"Time for {item.DisplayName}";

            ToastService.Show(
                $"Time for {item.DisplayName}",
                iqamahNote,
                showStopSoundButton: played,
                showDismissButton: false);
        }
    }

    private void OnPreIqamahStarted(PrayerScheduleItem item)
    {
        var played = false;
        if (Settings.EnablePreIqamahSound)
        {
            played = Audio.Play(Settings.IqamahSoundFile, "pre_iqamah", loop: false);
        }

        if (Settings.EnableIqamahToast)
        {
            var min = Settings.EffectivePreIqamahMinutes(item.Key);
            ToastService.Show(
                $"{item.DisplayName} Iqamah soon",
                $"Iqamah in {min} min ({item.IqamahTime:t})",
                showStopSoundButton: played);
        }
    }

    private void OnIqamahReached(PrayerScheduleItem item)
    {
        var played = false;
        if (Settings.EnableIqamahSound)
        {
            played = Audio.Play(Settings.IqamahSoundFile, "iqamah", loop: false);
        }

        if (Settings.EnableIqamahToast)
        {
            ToastService.Show(
                $"{item.DisplayName} Iqamah Now",
                "Stand up for prayer",
                showStopSoundButton: played,
                showDismissButton: false);
        }
    }

    private string? ResolveAdhanFile(string prayerKey)
    {
        var cfg = Settings.GetPrayer(prayerKey);
        if (!cfg.UseStandardAdhan)
            return cfg.CustomAdhanFile;

        var commonCfg = AwqatSalaat.Properties.Settings.Default.GetPrayerConfig(prayerKey);
        return commonCfg.EffectiveAdhanFile();
    }

    private void UpdateLocationLabel(Location? loc)
    {
        var city = !string.IsNullOrWhiteSpace(loc?.City) ? loc.City : Settings.City;
        var country = !string.IsNullOrWhiteSpace(loc?.Country) ? loc.Country : Settings.CountryCode;
        LocationLabel = string.IsNullOrWhiteSpace(city) ? country : $"{city}, {country}";
    }

    public void Dispose()
    {
        _timer.Stop();
        Audio.Dispose();
        ToastService.Cleanup();
    }
}
