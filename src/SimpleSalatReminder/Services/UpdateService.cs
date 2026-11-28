using Velopack;
using Velopack.Sources;

namespace SimpleSalatReminder.Services;

/// <summary>
/// Velopack-based auto-updater against the public GitHub Releases feed.
/// Architecture ported from the steering repo's electron-auto-update skill:
/// GitHub Releases is the only update feed, no token ships in the app, and
/// updates are consent-first — a download only starts after the user accepts
/// a prompt, and an install never interrupts a running session (it applies
/// on explicit restart or on quit).
/// </summary>
public sealed class UpdateService : IDisposable
{
    public const string RepoUrl = "https://github.com/gotoayman4/simple-salat-reminder";

    private static readonly TimeSpan FirstCheckDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RecheckInterval = TimeSpan.FromHours(4);

    private readonly UpdateManager _manager;
    private System.Threading.Timer? _recheckTimer;
    private UpdateInfo? _currentUpdate;
    private UpdateInfo? _downloadedUpdate;
    private int _busy;

    /// <summary>An update is available on the feed (version string). Raised from a background thread.</summary>
    public event Action<string>? UpdateFound;
    /// <summary>Download progress changed, 0-100.</summary>
    public event Action<int>? DownloadProgress;
    /// <summary>The accepted update finished downloading (version string).</summary>
    public event Action<string>? UpdateDownloaded;
    /// <summary>A user-initiated check found nothing newer.</summary>
    public event Action? UpToDate;
    /// <summary>A check or download failed (error message).</summary>
    public event Action<string>? CheckFailed;

    public UpdateService()
    {
        _manager = new UpdateManager(new GithubSource(RepoUrl, null, false));
    }

    /// <summary>False when running unpackaged (e.g. dotnet run from bin) — no update flow applies.</summary>
    public bool IsInstalled => _manager.IsInstalled;

    /// <summary>An update has been downloaded and will be applied on quit or explicit restart.</summary>
    public bool HasPendingInstall => _downloadedUpdate is not null;

    /// <summary>Checks now (user-initiated) and reports every outcome, including no-update and errors.</summary>
    public async Task CheckNowAsync()
    {
        if (!IsInstalled || Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var info = await _manager.CheckForUpdatesAsync();
            _currentUpdate = info is { IsDowngrade: false } ? info : null;
            if (_currentUpdate is null) UpToDate?.Invoke();
            else UpdateFound?.Invoke(_currentUpdate.TargetFullRelease.Version.ToString());
        }
        catch (Exception ex)
        {
            CheckFailed?.Invoke(ex.Message);
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    /// <summary>
    /// Schedules a silent background check shortly after startup, then every few hours.
    /// Silent checks never surface errors or no-update results — only real updates.
    /// </summary>
    public void StartPeriodicChecks()
    {
        if (!IsInstalled || _recheckTimer is not null) return;
        _recheckTimer = new System.Threading.Timer(async _ =>
        {
            if (!IsInstalled || Interlocked.Exchange(ref _busy, 1) == 1) return;
            try
            {
                var info = await _manager.CheckForUpdatesAsync();
                _currentUpdate = info is { IsDowngrade: false } ? info : null;
                if (_currentUpdate is not null)
                {
                    UpdateFound?.Invoke(_currentUpdate.TargetFullRelease.Version.ToString());
                }
            }
            catch
            {
                // Silent check failures are intentionally invisible to the user.
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }, null, FirstCheckDelay, RecheckInterval);
    }

    /// <summary>Downloads the update the user accepted. Progress 0-100 is reported via <see cref="DownloadProgress"/>.</summary>
    public async Task DownloadCurrentUpdateAsync()
    {
        if (!IsInstalled || Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var info = _currentUpdate;
            if (info is null) return;
            await _manager.DownloadUpdatesAsync(info, pct => DownloadProgress?.Invoke(pct));
            _downloadedUpdate = info;
            UpdateDownloaded?.Invoke(info.TargetFullRelease.Version.ToString());
        }
        catch (Exception ex)
        {
            CheckFailed?.Invoke(ex.Message);
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    /// <summary>Applies the downloaded update and restarts the app (user clicked 'restart now').</summary>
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
