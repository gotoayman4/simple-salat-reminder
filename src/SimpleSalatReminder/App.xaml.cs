using SimpleSalatReminder.Helpers;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using System.Windows;
using Velopack;

namespace SimpleSalatReminder;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private AppController? _controller;
    private TrayService? _tray;
    private MiniPillWindow? _miniPill;
    private PrayersFlyoutWindow? _flyout;
    private SettingsWindow? _settingsWindow;
    private UpdateService? _updateService;
    private UpdateWindow? _updateWindow;
    private bool _updateReadyToRestart;

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Velopack must process install/update hook arguments before anything else.
        VelopackApp.Build().Run();
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "SimpleSalatReminder_SingleInstance_Mutex", out bool isNew);
        if (!isNew)
        {
            // A Velopack update restart may race the old instance still exiting;
            // give it a short grace period before reporting "already running".
            try
            {
                if (_singleInstanceMutex.WaitOne(TimeSpan.FromSeconds(3)))
                {
                    isNew = true;
                }
            }
            catch (AbandonedMutexException)
            {
                isNew = true;
            }
        }
        if (!isNew)
        {
            System.Windows.MessageBox.Show("Simple Salat Reminder is already running in the system tray.", "Simple Salat Reminder",
                MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        _controller = new AppController();
        _tray = new TrayService();
        _miniPill = new MiniPillWindow(_controller);
        _flyout = new PrayersFlyoutWindow(_controller);

        _controller.StateUpdated += OnStateUpdated;
        _controller.SettingsApplied += () =>
        {
            _miniPill.ApplyAnchorPosition();
            OnStateUpdated();
        };

        _tray.ToggleFlyoutRequested += ToggleFlyout;
        _tray.TogglePillRequested += TogglePill;
        _tray.ResetPillPositionRequested += ResetPillPosition;
        _tray.RefreshRequested += async () => await _controller.RefreshAsync();
        _tray.DismissRequested += () => _controller.DismissActiveAlert();
        _tray.OpenSettingsRequested += OpenSettings;
        _tray.ExitRequested += ExitApp;
        _tray.UpdateCheckRequested += OnUpdateCheckRequested;
        _tray.UpdateInstallRequested += OnUpdateInstallRequested;
        _tray.BalloonClicked += OnUpdateBalloonClicked;

        _miniPill.FlyoutRequested += ToggleFlyout;
        _miniPill.SettingsRequested += OpenSettings;
        _miniPill.QuitRequested += ExitApp;

        _flyout.SettingsRequested += OpenSettings;
        ToastService.ShowPanelRequested += () => Dispatcher.Invoke(ToggleFlyout);

        _updateService = new UpdateService();
        _updateService.UpdateDownloaded += v => Dispatcher.Invoke(() => OnUpdateDownloaded(v));
        _updateService.CheckStarted += () => Dispatcher.Invoke(() => _tray?.SetUpdateState(UpdateMenuState.Checking));
        _updateService.CheckFinished += () => Dispatcher.Invoke(() => _tray?.SetUpdateState(
            _updateService.HasPendingInstall ? UpdateMenuState.Ready : UpdateMenuState.Idle));
        _updateService.UpToDate += () => Dispatcher.Invoke(() => OnUpdateUpToDate());
        _updateService.CheckFailed += msg => Dispatcher.Invoke(() => OnUpdateCheckFailed(msg));

        await _controller.StartAsync();

        _updateService.StartPeriodicChecks();

        if (!_controller.Settings.IsConfigured)
        {
            OpenSettings();
        }
    }

    private void OnStateUpdated()
    {
        if (_controller is null) return;
        Dispatcher.Invoke(() =>
        {
            _tray?.Update(_controller.CurrentSnapshot, _controller.Settings, _controller.Audio.IsPlaying);
            _miniPill?.RefreshView(_controller.CurrentSnapshot);
            if (_flyout?.IsVisible == true)
            {
                _flyout.RefreshView();
            }
        });
    }

    private void ToggleFlyout()
    {
        if (_flyout is null) return;
        if (_flyout.IsVisible)
        {
            _flyout.Hide();
            return;
        }

        _flyout.RefreshView();
        _flyout.Show();
        _flyout.UpdateLayout();
        _flyout.PositionNearAnchor(_miniPill);
        _flyout.Activate();
    }

    private async void TogglePill()
    {
        if (_controller is null) return;
        _controller.Settings.Appearance.ViewMode =
            _controller.Settings.Appearance.ViewMode == FixedViewMode.TrayAndMiniPill
                ? FixedViewMode.TrayOnly
                : FixedViewMode.TrayAndMiniPill;
        await _controller.ApplySettingsAsync(_controller.Settings, serviceChanged: false);
    }

    private void ResetPillPosition()
    {
        if (_controller is null || _miniPill is null) return;
        _controller.Settings.Appearance.Anchor = PillAnchor.BottomRight;
        _controller.Settings.Appearance.CustomLeft = null;
        _controller.Settings.Appearance.CustomTop = null;
        SettingsStore.Save(_controller.Settings);
        _miniPill.ApplyAnchorPosition();
    }

    private void OpenSettings()
    {
        if (_controller is null) return;
        if (_settingsWindow is { IsVisible: true })
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(_controller);
        _settingsWindow.UpdateCheckRequested += OnUpdateCheckRequested;
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void ExitApp()
    {
        _miniPill?.AllowClose();
        _tray?.Dispose();
        _controller?.Dispose();
        _singleInstanceMutex?.Dispose();
        // A downloaded-but-not-installed update is applied as we quit — never mid-session.
        if (_updateService?.HasPendingInstall == true)
        {
            try
            {
                _updateService.ApplyPendingUpdateOnExit();
                return;
            }
            catch
            {
                // fall through to a normal exit
            }
        }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _miniPill?.AllowClose();
        _tray?.Dispose();
        _controller?.Dispose();
        _updateService?.Dispose();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    /// <summary>
    /// Manual update check. Every path answers the user: an acknowledgement, an
    /// explanation, or the outcome — never a silent no-op.
    /// </summary>
    private void OnUpdateCheckRequested()
    {
        if (_tray is null || _updateService is null) return;

        var response = UpdateService.DecideResponse(_updateService.IsInstalled, _updateService.IsChecking);
        var messageKey = UpdateService.ResponseMessageKey(response);

        if (response != UpdateCheckResponse.StartCheck)
        {
            ShowUpdateOutcome(LocalizationService.Get(messageKey), offerInstall: false);
            return;
        }

        // Acknowledge the click inside the app right away: the check itself takes seconds.
        ShowUpdateChecking();
        _ = _updateService.CheckNowAsync();
    }

    private void OnUpdateUpToDate()
    {
        var message = UpdateService.UpToDateMessage(AppHelpers.GetAppVersion());
        _tray?.ShowBalloon(LocalizationService.Get("Update.Title"), LocalizationService.Get("Update.UpToDate"));
        ShowUpdateOutcome(message, offerInstall: false);
    }

    private void OnUpdateCheckFailed(string reason)
    {
        var message = string.Format(LocalizationService.Get("Update.Failed"), reason);
        _tray?.ShowBalloon(LocalizationService.Get("Update.Title"), message);
        ShowUpdateOutcome(message, offerInstall: false);
    }

    /// <summary>Shows the update window, creating it when needed.</summary>
    private UpdateWindow EnsureUpdateWindow()
    {
        if (_updateWindow is not null && _updateWindow.IsVisible) return _updateWindow;

        var window = new UpdateWindow();
        window.InstallRequested += InstallPendingUpdate;
        window.Closed += (_, _) =>
        {
            // Only clear the field if this is still the current window.
            if (ReferenceEquals(_updateWindow, window)) _updateWindow = null;
        };
        _updateWindow = window;
        return window;
    }

    private void ShowUpdateChecking()
    {
        var window = EnsureUpdateWindow();
        window.ShowChecking();
        if (!window.IsVisible) window.Show();
        window.Activate();
    }

    private void ShowUpdateOutcome(string message, bool offerInstall, bool activate = true)
    {
        var window = EnsureUpdateWindow();
        window.ShowOutcome(message, offerInstall);
        if (!window.IsVisible)
        {
            if (activate) window.Show();
            else window.ShowPassive();
        }
        else if (activate)
        {
            window.Activate();
        }
    }

    /// <summary>The single update notification: the download is already done; installing is the user's call.</summary>
    private void OnUpdateDownloaded(string version)
    {
        _updateReadyToRestart = true;
        _tray?.SetUpdateState(UpdateMenuState.Ready);
        _tray?.ShowBalloon(LocalizationService.Get("Update.Title"),
            string.Format(LocalizationService.Get("Update.Ready"), version));

        // A background download must not steal focus from whatever the user is doing.
        ShowUpdateOutcome(UpdateService.ReadyMessage(version), offerInstall: true, activate: false);
    }

    private void OnUpdateInstallRequested()
    {
        InstallPendingUpdate();
    }

    private void OnUpdateBalloonClicked()
    {
        InstallPendingUpdate();
    }

    private void InstallPendingUpdate()
    {
        if (_tray is null || _updateService is null) return;
        if (!_updateReadyToRestart) return;

        _updateReadyToRestart = false;
        try
        {
            _updateService.ApplyPendingUpdateAndRestart();
        }
        catch
        {
            // keep the app running if the apply fails
        }
    }
}
