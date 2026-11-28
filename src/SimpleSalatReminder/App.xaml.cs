using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using System.Windows;

namespace SimpleSalatReminder;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private AppController? _controller;
    private TrayService? _tray;
    private MiniPillWindow? _miniPill;
    private PrayersFlyoutWindow? _flyout;
    private SettingsWindow? _settingsWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "SimpleSalatReminder_SingleInstance_Mutex", out bool isNew);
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

        _miniPill.FlyoutRequested += ToggleFlyout;
        _miniPill.SettingsRequested += OpenSettings;
        _miniPill.QuitRequested += ExitApp;

        _flyout.SettingsRequested += OpenSettings;
        ToastService.ShowPanelRequested += () => Dispatcher.Invoke(ToggleFlyout);

        await _controller.StartAsync();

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
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void ExitApp()
    {
        _tray?.Dispose();
        _controller?.Dispose();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _controller?.Dispose();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
