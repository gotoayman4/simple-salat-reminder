using AwqatSalaat.Helpers;
using SimpleSalatReminder.Helpers;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;

namespace SimpleSalatReminder.Views;

public partial class PrayersFlyoutWindow : Window
{
    private readonly AppController _controller;

    public event Action? SettingsRequested;

    public PrayersFlyoutWindow(AppController controller)
    {
        _controller = controller;
        InitializeComponent();
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        AppHelpers.HideFromAltTab(this);
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        Hide();
    }

    public void PositionNearAnchor(Window? pill)
    {
        var wa = SystemParameters.WorkArea;
        const double gap = 10;
        var w = ActualWidth > 0 ? ActualWidth : 330;
        var h = ActualHeight > 0 ? ActualHeight : 380;

        if (pill is not null && pill.IsVisible)
        {
            Left = Math.Clamp(pill.Left + pill.ActualWidth - w, wa.Left + 8, wa.Right - w - 8);
            var above = pill.Top - h - gap;
            Top = above >= wa.Top + 8 ? above : Math.Min(wa.Bottom - h - 8, pill.Top + pill.ActualHeight + gap);
        }
        else
        {
            Left = wa.Right - w - 12;
            Top = wa.Bottom - h - 12;
        }
    }

    public void RefreshView()
    {
        var app = _controller.Settings;
        var lang = app.DisplayLanguage;
        var snap = _controller.CurrentSnapshot;
        var isDark = AppHelpers.ResolveIsDark(app.Appearance.Theme);

        FlowDirection = LocalizationService.IsRtl(lang)
            ? System.Windows.FlowDirection.RightToLeft
            : System.Windows.FlowDirection.LeftToRight;

        TitleText.Text = LocalizationService.Get("App.Title", lang);
        ColPrayerHeader.Text = LocalizationService.Get("Flyout.PrayerHeader", lang);
        ColAdhanHeader.Text = LocalizationService.Get("Flyout.AdhanHeader", lang);
        ColIqamahHeader.Text = LocalizationService.Get("Flyout.IqamahHeader", lang);
        MuteBtn.Content = LocalizationService.Get("Common.Mute", lang);
        DismissBtn.Content = LocalizationService.Get("Common.Dismiss", lang);
        var refreshTip = LocalizationService.Get("Flyout.RefreshTip", lang);
        var settingsTip = LocalizationService.Get("Flyout.SettingsTip", lang);
        RefreshBtn.ToolTip = refreshTip;
        SettingsBtn.ToolTip = settingsTip;

        // The icon buttons carry a vector glyph instead of text, so name them for assistive tech.
        AutomationProperties.SetName(RefreshBtn, refreshTip);
        AutomationProperties.SetName(SettingsBtn, settingsTip);

        CardBorder.Background = new SolidColorBrush(isDark ? System.Windows.Media.Color.FromRgb(28, 28, 35) : Colors.White);
        CardBorder.BorderBrush = new SolidColorBrush(isDark ? System.Windows.Media.Color.FromArgb(65, 255, 255, 255) : System.Windows.Media.Color.FromArgb(40, 0, 0, 0));
        Foreground = new SolidColorBrush(isDark ? Colors.White : System.Windows.Media.Color.FromRgb(15, 23, 42));

        // Vector icons follow the card theme so they stay legible on both light and dark surfaces.
        var iconBrush = new SolidColorBrush(isDark ? System.Windows.Media.Color.FromRgb(229, 231, 235) : System.Windows.Media.Color.FromRgb(31, 41, 55));
        RefreshIconPath.Fill = iconBrush;
        SettingsIconPath.Fill = iconBrush;
        DateBox.Background = new SolidColorBrush(isDark ? System.Windows.Media.Color.FromRgb(39, 39, 48) : System.Windows.Media.Color.FromRgb(241, 245, 249));

        LocationText.Text = string.IsNullOrWhiteSpace(_controller.LocationLabel) ? app.City : _controller.LocationLabel;
        MuteBtn.Visibility = _controller.Audio.IsPlaying ? Visibility.Visible : Visibility.Collapsed;
        DismissBtn.Visibility = snap.IsAlertActive ? Visibility.Visible : Visibility.Collapsed;

        // Dates
        var displayDate = snap.DisplayedDate == DateTime.MinValue ? DateTime.Today : snap.DisplayedDate;
        var culture = LocaleManager.Default.Current;
        HijriDateText.Text = HijriDateHelper.Format(displayDate, "dddd، dd MMMM yyyy", culture);
        GregorianDateText.Text = displayDate.ToString("dd MMMM yyyy", LocaleManager.Default.CurrentCulture);

        // Banner
        var accent = snap.Phase switch
        {
            ReminderPhase.PreAdhan => AppHelpers.ParseColor(app.Appearance.PreAdhanColorHex, System.Windows.Media.Color.FromRgb(217, 119, 6)),
            ReminderPhase.WaitingForIqamah => AppHelpers.ParseColor(app.Appearance.IqamahColorHex, System.Windows.Media.Color.FromRgb(5, 150, 105)),
            ReminderPhase.PreIqamah => AppHelpers.ParseColor(app.Appearance.PreIqamahColorHex, System.Windows.Media.Color.FromRgb(220, 38, 38)),
            _ => System.Windows.Media.Color.FromRgb(37, 99, 235)
        };
        BannerBox.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(45, accent.R, accent.G, accent.B));

        if (snap.ActivePrayer is not null)
        {
            var cd = AppHelpers.FormatCountdown(snap.Countdown, true);
            BannerTitle.Text = snap.IsIqamahPhase
                ? $"{snap.ActivePrayer.DisplayName} — {LocalizationService.Get("Pill.Iqamah", lang)}"
                : $"{LocalizationService.Get("Flyout.Next", lang)}: {snap.ActivePrayer.DisplayName}";
            BannerSubtitle.Text = snap.IsIqamahPhase
                ? string.Format(LocalizationService.Get("Flyout.IqamahIn", lang), cd, AppHelpers.FormatTime(snap.ActivePrayer.IqamahTime!.Value, app))
                : string.Format(LocalizationService.Get("Flyout.AdhanAt", lang), AppHelpers.FormatTime(snap.ActivePrayer.AdhanTime, app), cd);
        }
        else
        {
            BannerTitle.Text = _controller.IsRefreshing ? LocalizationService.Get("Flyout.Refreshing", lang) : LocalizationService.Get("Flyout.NoSchedule", lang);
            BannerSubtitle.Text = LocalizationService.Get("Flyout.ConfigureHint", lang);
        }

        if (!string.IsNullOrWhiteSpace(_controller.ErrorMessage))
        {
            ErrorText.Text = _controller.ErrorMessage;
            ErrorText.Visibility = Visibility.Visible;
        }
        else
        {
            ErrorText.Visibility = Visibility.Collapsed;
        }

        // Rows
        var activeBg = new SolidColorBrush(System.Windows.Media.Color.FromArgb(35, accent.R, accent.G, accent.B));
        var minShort = LocalizationService.Get("Common.MinShort", lang);
        PrayersList.ItemsSource = _controller.DayItems
            .Where(i => i.IsVisible)
            .Select(i => new
            {
                Name = i.DisplayName,
                AdhanText = AppHelpers.FormatTime(i.AdhanTime, app),
                IqamahText = i.IqamahTime.HasValue
                    ? $"{AppHelpers.FormatTime(i.IqamahTime.Value, app)} (+{i.IqamahOffsetMinutes}{minShort})"
                    : "—",
                FontWeight = i.IsActive ? FontWeights.SemiBold : FontWeights.Normal,
                RowOpacity = i.IsPassed ? 0.5 : 1.0,
                IqamahOpacity = i.IqamahTime.HasValue ? (i.IsPassed ? 0.5 : 0.85) : 0.35,
                RowBackground = i.IsActive ? activeBg : System.Windows.Media.Brushes.Transparent
            })
            .ToList();
    }

    internal object RefreshButtonContentForTest => RefreshBtn.Content;
    internal object SettingsButtonContentForTest => SettingsBtn.Content;
    internal string RefreshButtonNameForTest => AutomationProperties.GetName(RefreshBtn);
    internal string SettingsButtonNameForTest => AutomationProperties.GetName(SettingsBtn);

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await _controller.RefreshAsync();
    private void Mute_Click(object sender, RoutedEventArgs e) => _controller.Audio.Stop();
    private void Dismiss_Click(object sender, RoutedEventArgs e) => _controller.DismissActiveAlert();
    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        SettingsRequested?.Invoke();
    }
}
