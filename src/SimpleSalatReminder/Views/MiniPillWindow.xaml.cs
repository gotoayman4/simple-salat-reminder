using AwqatSalaat.Helpers;
using Microsoft.Win32;
using SimpleSalatReminder.Helpers;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SimpleSalatReminder.Views;

public partial class MiniPillWindow : Window
{
    private readonly AppController _controller;
    private System.Windows.Point _dragStartPoint;
    private bool _isMouseDown;
    private bool _didDrag;
    private bool _positionInitialized;
    private bool _allowClose;
    private Rect _lastWorkArea;

    public event Action? FlyoutRequested;
    public event Action? SettingsRequested;
    public event Action? QuitRequested;

    public MiniPillWindow(AppController controller)
    {
        _controller = controller;
        InitializeComponent();
        SizeChanged += (_, _) =>
        {
            if (_controller.Settings.Appearance.Anchor != PillAnchor.Custom)
            {
                ApplyAnchorPosition();
            }
        };
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Closed += (_, _) => SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
    }

    internal void AllowClose() => _allowClose = true;

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            EnsureVisiblePosition(forceReanchor: true);
            if (IsVisible)
            {
                AppHelpers.EnsureTopmostNoActivate(this, force: true);
            }
        });
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        AppHelpers.HideFromAltTab(this);
        ApplyAnchorPosition();
        _positionInitialized = true;
    }

    public void RefreshView(ReminderSnapshot snapshot)
    {
        var app = _controller.Settings;
        var ui = app.Appearance;

        if (ui.ViewMode == FixedViewMode.TrayOnly)
        {
            if (IsVisible) Hide();
            return;
        }

        if (ui.AutoHideInFullscreen && AppHelpers.IsForegroundAppFullscreen())
        {
            if (IsVisible) Hide();
            return;
        }

        if (!IsVisible)
        {
            Show();
            AppHelpers.EnsureTopmostNoActivate(this, force: true);
        }
        else if (WindowState != WindowState.Normal)
        {
            WindowState = WindowState.Normal;
            AppHelpers.EnsureTopmostNoActivate(this, force: true);
        }
        else
        {
            AppHelpers.EnsureTopmostNoActivate(this, force: false);
        }

        if (!_positionInitialized)
        {
            ApplyAnchorPosition();
            _positionInitialized = true;
        }
        else
        {
            EnsureVisiblePosition(forceReanchor: false);
        }

        FlowDirection = LocaleManager.Default.CurrentCulture.TextInfo.IsRightToLeft
            ? System.Windows.FlowDirection.RightToLeft
            : System.Windows.FlowDirection.LeftToRight;

        var lang = app.DisplayLanguage;
        OpenFlyoutMenuItem.Header = LocalizationService.Get("Tray.Open", lang);
        HidePillMenuItem.Header = LocalizationService.Get("Tray.HidePill", lang);
        ResetPosMenuItem.Header = LocalizationService.Get("Tray.ResetPos", lang);
        DismissMenuItem.Header = LocalizationService.Get("Tray.Dismiss", lang);
        SettingsMenuItem.Header = LocalizationService.Get("Common.Settings", lang);
        QuitMenuItem.Header = LocalizationService.Get("Common.Quit", lang);
        DismissMenuItem.IsEnabled = _controller.Audio.IsPlaying || snapshot.IsAlertActive;

        // Colors & Theme
        var isDark = AppHelpers.ResolveIsDark(ui.Theme);
        var baseBg = isDark ? System.Windows.Media.Color.FromRgb(28, 28, 34) : System.Windows.Media.Color.FromRgb(248, 250, 252);
        var baseFg = isDark ? Colors.White : System.Windows.Media.Color.FromRgb(15, 23, 42);
        var borderCol = isDark ? System.Windows.Media.Color.FromArgb(60, 255, 255, 255) : System.Windows.Media.Color.FromArgb(45, 0, 0, 0);

        System.Windows.Media.Color accent = snapshot.Phase switch
        {
            ReminderPhase.PreAdhan => AppHelpers.ParseColor(ui.PreAdhanColorHex, System.Windows.Media.Color.FromRgb(217, 119, 6)),
            ReminderPhase.WaitingForIqamah => AppHelpers.ParseColor(ui.IqamahColorHex, System.Windows.Media.Color.FromRgb(5, 150, 105)),
            ReminderPhase.PreIqamah => AppHelpers.ParseColor(ui.PreIqamahColorHex, System.Windows.Media.Color.FromRgb(220, 38, 38)),
            _ => System.Windows.Media.Color.FromRgb(59, 130, 246)
        };

        if (snapshot.IsAlertActive)
        {
            var alpha = (byte)Math.Clamp((int)(ui.Opacity * 255), 90, 255);
            PillBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, accent.R, accent.G, accent.B));
            PillBorder.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, 255, 255, 255));
            Foreground = System.Windows.Media.Brushes.White;
        }
        else
        {
            var alpha = (byte)Math.Clamp((int)(ui.Opacity * 255), 90, 255);
            PillBorder.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, baseBg.R, baseBg.G, baseBg.B));
            PillBorder.BorderBrush = new SolidColorBrush(borderCol);
            Foreground = new SolidColorBrush(baseFg);
        }

        PillBorder.CornerRadius = new CornerRadius(ui.CornerRadius);
        FontSize = ui.FontSize;

        var dotBrush = snapshot.IsAlertActive ? System.Windows.Media.Brushes.White : new SolidColorBrush(accent);
        StatusDot.Fill = dotBrush;
        CmpDot.Fill = dotBrush;
        MinDot.Fill = dotBrush;

        // Content strings
        var prayerName = snapshot.ActivePrayer?.DisplayName ?? (_controller.IsRefreshing ? LocalizationService.Get("Pill.Loading", lang) : LocalizationService.Get("Pill.Setup", lang));
        var timeStr = snapshot.ActivePrayer is not null ? AppHelpers.FormatTime(snapshot.ActivePrayer.AdhanTime, app) : "--:--";
        var cdStr = AppHelpers.FormatCountdown(snapshot.Countdown, ui.ShowSeconds);
        var phaseText = snapshot.IsIqamahPhase ? LocalizationService.Get("Pill.Iqamah", lang) : LocalizationService.Get("Pill.In", lang);

        // Layout switching
        StandardPanel.Visibility = ui.PillLayout == PillLayoutMode.Standard ? Visibility.Visible : Visibility.Collapsed;
        CompactPanel.Visibility = ui.PillLayout == PillLayoutMode.Compact ? Visibility.Visible : Visibility.Collapsed;
        MinimalPanel.Visibility = ui.PillLayout == PillLayoutMode.Minimal ? Visibility.Visible : Visibility.Collapsed;

        // Standard
        StdPrayerName.Text = prayerName;
        StdPrayerName.Visibility = ui.ShowPrayerName ? Visibility.Visible : Visibility.Collapsed;
        StdPrayerTime.Text = timeStr;
        StdPrayerTime.Visibility = ui.ShowPrayerTime ? Visibility.Visible : Visibility.Collapsed;
        StdPhaseLabel.Text = phaseText;
        StdPhaseLabel.Visibility = (ui.ShowCountdown && (snapshot.IsIqamahPhase ? ui.ShowIqamahBadge : true))
            ? Visibility.Visible : Visibility.Collapsed;
        StdCountdown.Text = cdStr;
        StdCountdown.Visibility = ui.ShowCountdown ? Visibility.Visible : Visibility.Collapsed;

        // Compact
        CmpPrayerName.Text = prayerName;
        CmpPrayerName.Visibility = ui.ShowPrayerName ? Visibility.Visible : Visibility.Collapsed;
        CmpPrayerTime.Text = timeStr;
        CmpPrayerTime.Visibility = ui.ShowPrayerTime ? Visibility.Visible : Visibility.Collapsed;
        CmpBadge.Text = snapshot.IsIqamahPhase ? LocalizationService.Get("Pill.Iqamah", lang) : "•";
        CmpBadge.Visibility = (ui.ShowCountdown && (!snapshot.IsIqamahPhase || ui.ShowIqamahBadge))
            ? Visibility.Visible : Visibility.Collapsed;
        CmpCountdown.Text = cdStr;
        CmpCountdown.Visibility = ui.ShowCountdown ? Visibility.Visible : Visibility.Collapsed;

        // Minimal
        MinBadge.Text = snapshot.IsIqamahPhase && ui.ShowIqamahBadge ? LocalizationService.Get("Pill.Iqamah", lang) : "";
        MinBadge.Visibility = string.IsNullOrEmpty(MinBadge.Text) ? Visibility.Collapsed : Visibility.Visible;
        MinCountdown.Text = ui.ShowCountdown ? cdStr : timeStr;
    }

    public void ApplyAnchorPosition()
    {
        var ui = _controller.Settings.Appearance;
        var wa = SystemParameters.WorkArea;
        _lastWorkArea = wa;
        const double margin = 12;

        var w = ActualWidth > 0 ? ActualWidth : 150;
        var h = ActualHeight > 0 ? ActualHeight : 48;

        switch (ui.Anchor)
        {
            case PillAnchor.Custom when ui.CustomLeft.HasValue && ui.CustomTop.HasValue:
                Left = Math.Clamp(ui.CustomLeft.Value, wa.Left, Math.Max(wa.Left, wa.Right - w));
                Top = Math.Clamp(ui.CustomTop.Value, wa.Top, Math.Max(wa.Top, wa.Bottom - h));
                break;
            case PillAnchor.BottomLeft:
                Left = wa.Left + margin;
                Top = wa.Bottom - h - margin;
                break;
            case PillAnchor.TopRight:
                Left = wa.Right - w - margin;
                Top = wa.Top + margin;
                break;
            case PillAnchor.TopLeft:
                Left = wa.Left + margin;
                Top = wa.Top + margin;
                break;
            default: // BottomRight (right above tray!)
                Left = wa.Right - w - margin;
                Top = wa.Bottom - h - margin;
                break;
        }
    }

    private void EnsureVisiblePosition(bool forceReanchor)
    {
        var ui = _controller.Settings.Appearance;
        var wa = SystemParameters.WorkArea;

        if (ui.Anchor != PillAnchor.Custom)
        {
            if (forceReanchor || wa != _lastWorkArea)
            {
                ApplyAnchorPosition();
            }
            return;
        }

        var w = ActualWidth > 0 ? ActualWidth : 150;
        var h = ActualHeight > 0 ? ActualHeight : 48;
        if (NeedsVirtualScreenRescue(
                Left, Top, w, h,
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth,
                SystemParameters.VirtualScreenHeight))
        {
            Left = Math.Clamp(double.IsNaN(Left) ? wa.Right - w - 12 : Left, wa.Left, Math.Max(wa.Left, wa.Right - w));
            Top = Math.Clamp(double.IsNaN(Top) ? wa.Bottom - h - 12 : Top, wa.Top, Math.Max(wa.Top, wa.Bottom - h));
            ui.CustomLeft = Left;
            ui.CustomTop = Top;
        }
    }

    internal static bool NeedsVirtualScreenRescue(
        double left, double top, double width, double height,
        double vLeft, double vTop, double vWidth, double vHeight)
    {
        if (double.IsNaN(left) || double.IsNaN(top)) return true;
        const double minOverlap = 24;
        var reqX = Math.Min(minOverlap, Math.Max(1, width));
        var reqY = Math.Min(minOverlap, Math.Max(1, height));
        return left + width < vLeft + reqX
            || left > vLeft + vWidth - reqX
            || top + height < vTop + reqY
            || top > vTop + vHeight - reqY;
    }

    private void Root_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        _isMouseDown = true;
        _didDrag = false;
        _dragStartPoint = e.GetPosition(this);
    }

    private void Root_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isMouseDown || e.LeftButton != MouseButtonState.Pressed) return;
        var pos = e.GetPosition(this);
        if (Math.Abs(pos.X - _dragStartPoint.X) > 4 || Math.Abs(pos.Y - _dragStartPoint.Y) > 4)
        {
            _didDrag = true;
            _isMouseDown = false;
            DragMove();

            _controller.Settings.Appearance.Anchor = PillAnchor.Custom;
            _controller.Settings.Appearance.CustomLeft = Left;
            _controller.Settings.Appearance.CustomTop = Top;
            SettingsStore.Save(_controller.Settings);
        }
    }

    private void Root_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        var wasClick = _isMouseDown && !_didDrag;
        _isMouseDown = false;
        _didDrag = false;

        if (wasClick)
        {
            FlyoutRequested?.Invoke();
        }
    }

    private void OpenFlyout_Click(object sender, RoutedEventArgs e) => FlyoutRequested?.Invoke();

    private async void HidePill_Click(object sender, RoutedEventArgs e)
    {
        _controller.Settings.Appearance.ViewMode = FixedViewMode.TrayOnly;
        await _controller.ApplySettingsAsync(_controller.Settings, serviceChanged: false);
    }

    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        _controller.Settings.Appearance.Anchor = PillAnchor.BottomRight;
        _controller.Settings.Appearance.CustomLeft = null;
        _controller.Settings.Appearance.CustomTop = null;
        SettingsStore.Save(_controller.Settings);
        ApplyAnchorPosition();
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e) => _controller.DismissActiveAlert();
    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();
    private void Quit_Click(object sender, RoutedEventArgs e) => QuitRequested?.Invoke();
}
