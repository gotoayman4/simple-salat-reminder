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
            Engine.SetSchedule(cached.Times);
            UpdateLocationLabel(cached.Location);
            EvaluateNow(raiseEvents: false);
        }

        _timer.Start();
        await RefreshAsync();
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
                // If after Isha and next day is in a new month, fetch next month too
                Engine.SetSchedule(data.Times);
                var (snap, _) = Engine.Evaluate(now, raiseEvents: false);
                if (snap.DisplayedDate.Month != now.Month && Settings.Service != PrayerTimesService.QCH)
                {
                    var nextMonthData = await _dataService.FetchMonthAsync(Settings, snap.DisplayedDate);
                    if (nextMonthData.Times is { Count: > 0 })
                    {
                        foreach (var kv in nextMonthData.Times)
                        {
                            data.Times[kv.Key] = kv.Value;
                        }
                        Engine.SetSchedule(data.Times);
                    }
                }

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
