using Velopack;
using Velopack.Sources;

namespace SimpleSalatReminder.Services;

/// <summary>
/// Velopack-based auto-updater against the public GitHub Releases feed.
/// GitHub Releases is the only update feed and no token ships in the app.
/// Checks are silent (~30 s after startup, then 4-hourly); when a newer
/// release is found it is downloaded automatically in the background and the
/// user sees exactly one notification — click the tray balloon to install and
/// restart now, or the update is simply applied the next time the app exits.
/// An install never interrupts a running session.
/// Owner decision 2026-11-28 (after the first live update showed three
/// prompts): the download is automatic, consent applies to the install only.
/// </summary>
public sealed class UpdateService : IDisposable
{
    public const string RepoUrl = "https://github.com/gotoayman4/simple-salat-reminder";

    private static readonly TimeSpan FirstCheckDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RecheckInterval = TimeSpan.FromHours(4);

    private readonly UpdateManager _manager;
    private System.Threading.Timer? _recheckTimer;
    private UpdateInfo? _downloadedUpdate;
    private int _busy;

    /// <summary>An update finished downloading and is ready to install (version string). Raised from a background thread.</summary>
    public event Action<string>? UpdateDownloaded;
    /// <summary>A user-initiated check found nothing newer.</summary>
    public event Action? UpToDate;
    /// <summary>A user-initiated check or download failed (error message).</summary>
    public event Action<string>? CheckFailed;

    public UpdateService()
    {
        _manager = new UpdateManager(new GithubSource(RepoUrl, null, false));
    }

    /// <summary>False when running unpackaged (e.g. dotnet run from bin) — no update flow applies.</summary>
    public bool IsInstalled => _manager.IsInstalled;

    /// <summary>An update has been downloaded and will be applied on quit or explicit restart.</summary>
    public bool HasPendingInstall => _downloadedUpdate is not null;

    /// <summary>
    /// User-initiated check: finds an update, downloads it automatically, and
    /// reports every outcome (ready / up-to-date / failed) as a single balloon.
    /// </summary>
    public Task CheckNowAsync() => CheckAndDownloadAsync(silent: false);

    /// <summary>
    /// Schedules a silent background check shortly after startup, then every few
    /// hours. Updates are downloaded automatically; the ready-to-install prompt
    /// is the only surfaced outcome, and all errors stay invisible (the next
    /// periodic cycle retries).
    /// </summary>
    public void StartPeriodicChecks()
    {
        if (!IsInstalled || _recheckTimer is not null) return;
        _recheckTimer = new System.Threading.Timer(
            _ => _ = CheckAndDownloadAsync(silent: true), null, FirstCheckDelay, RecheckInterval);
    }

    private async Task CheckAndDownloadAsync(bool silent)
    {
        if (!IsInstalled || Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var info = await _manager.CheckForUpdatesAsync();
            var update = info is { IsDowngrade: false } ? info : null;
            if (update is null)
            {
                if (!silent) UpToDate?.Invoke();
                return;
            }

            var version = update.TargetFullRelease.Version.ToString();

            // Already downloaded? A silent check stays quiet (no repeat prompts
            // every 4 hours); a manual check reminds the user it is waiting to be
            // installed, without downloading again.
            if (_downloadedUpdate is not null &&
                _downloadedUpdate.TargetFullRelease.Version == update.TargetFullRelease.Version)
            {
                if (!silent) UpdateDownloaded?.Invoke(version);
                return;
            }

            try
            {
                await _manager.DownloadUpdatesAsync(update);
                _downloadedUpdate = update;
                UpdateDownloaded?.Invoke(version);
            }
            catch (Exception ex)
            {
                // Silent failures are retried on the next periodic check;
                // a user-initiated check reports the failure.
                if (!silent) CheckFailed?.Invoke(ex.Message);
            }
        }
        catch (Exception ex)
        {
            if (!silent) CheckFailed?.Invoke(ex.Message);
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    /// <summary>Applies the downloaded update and restarts the app (user clicked the install balloon).</summary>
    public void ApplyPendingUpdateAndRestart()
    {
        if (!IsInstalled || _downloadedUpdate is not { } update) return;
        _manager.ApplyUpdatesAndRestart(update);
    }

    /// <summary>Applies the downloaded update as the app quits — never returns (exits the process).</summary>
    public void ApplyPendingUpdateOnExit()
    {
        if (!IsInstalled || _downloadedUpdate is not { } update) return;
        _manager.ApplyUpdatesAndExit(update);
    }

    public void Dispose()
    {
        _recheckTimer?.Dispose();
    }
}
