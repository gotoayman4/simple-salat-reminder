using SimpleSalatReminder.Helpers;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace SimpleSalatReminder.Services;

/// <summary>State of the tray's update entry, so the action always shows where the update flow stands.</summary>
public enum UpdateMenuState
{
    Idle,
    Checking,
    Ready,
}

public sealed class TrayService : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private readonly System.Windows.Forms.NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.ToolStripMenuItem _openItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _togglePillItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _resetPosItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _dismissItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _refreshItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _updateItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _settingsItem;
    private readonly System.Windows.Forms.ToolStripMenuItem _quitItem;
    private string _lastBadgeKey = string.Empty;
    private string _lastLang = "en";
    private UpdateMenuState _updateState = UpdateMenuState.Idle;

    public event Action? ToggleFlyoutRequested;
    public event Action? TogglePillRequested;
    public event Action? ResetPillPositionRequested;
    public event Action? OpenSettingsRequested;
    public event Action? RefreshRequested;
    public event Action? DismissRequested;
    public event Action? ExitRequested;
    public event Action? UpdateCheckRequested;
    public event Action? UpdateInstallRequested;
    public event Action? BalloonClicked;

    public TrayService()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        _openItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Tray.Open"), null, (_, _) => ToggleFlyoutRequested?.Invoke());
        _togglePillItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Tray.ShowPill"), null, (_, _) => TogglePillRequested?.Invoke());
        _resetPosItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Tray.ResetPos"), null, (_, _) => ResetPillPositionRequested?.Invoke());
        _dismissItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Tray.Dismiss"), null, (_, _) => DismissRequested?.Invoke());
        _refreshItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Common.Refresh"), null, (_, _) => RefreshRequested?.Invoke());
        _updateItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Tray.CheckUpdates"), null, (_, _) =>
        {
            // A downloaded update installs from the menu too — the balloon is not the only way in.
            if (_updateState == UpdateMenuState.Ready) UpdateInstallRequested?.Invoke();
            else UpdateCheckRequested?.Invoke();
        });
        _settingsItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Common.Settings"), null, (_, _) => OpenSettingsRequested?.Invoke());
        _quitItem = new System.Windows.Forms.ToolStripMenuItem(LocalizationService.Get("Common.Quit"), null, (_, _) => ExitRequested?.Invoke());

        menu.Items.Add(_openItem);
        menu.Items.Add(_togglePillItem);
        menu.Items.Add(_resetPosItem);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(_dismissItem);
        menu.Items.Add(_refreshItem);
        menu.Items.Add(_updateItem);
        menu.Items.Add(_settingsItem);
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add(_quitItem);

        _notifyIcon = new System.Windows.Forms.NotifyIcon
        {
            Visible = true,
            Text = LocalizationService.Get("App.Title"),
            ContextMenuStrip = menu
        };

        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left)
            {
                ToggleFlyoutRequested?.Invoke();
            }
        };

        _notifyIcon.BalloonTipClicked += (_, _) => BalloonClicked?.Invoke();

        UpdateIcon("--", Color.FromArgb(45, 55, 72));
    }

    public void Update(ReminderSnapshot snapshot, AppSettings settings, bool isAudioPlaying)
    {
        var lang = settings.DisplayLanguage;
        _lastLang = lang;
        _openItem.Text = LocalizationService.Get("Tray.Open", lang);
        _togglePillItem.Text = settings.Appearance.ViewMode == FixedViewMode.TrayAndMiniPill
            ? LocalizationService.Get("Tray.HidePill", lang)
            : LocalizationService.Get("Tray.ShowPill", lang);
        _resetPosItem.Text = LocalizationService.Get("Tray.ResetPos", lang);
        _dismissItem.Text = LocalizationService.Get("Tray.Dismiss", lang);
        _refreshItem.Text = LocalizationService.Get("Common.Refresh", lang);
        _updateItem.Text = _updateState switch
        {
            UpdateMenuState.Checking => LocalizationService.Get("Tray.CheckingUpdates", lang),
            UpdateMenuState.Ready => LocalizationService.Get("Tray.UpdateReady", lang),
            _ => LocalizationService.Get("Tray.CheckUpdates", lang),
        };
        _settingsItem.Text = LocalizationService.Get("Common.Settings", lang);
        _quitItem.Text = LocalizationService.Get("Common.Quit", lang);
        _dismissItem.Enabled = isAudioPlaying || snapshot.IsAlertActive;

        if (snapshot.ActivePrayer is null)
        {
            _notifyIcon.Text = LocalizationService.Get("App.Title", lang);
            UpdateIcon("--", Color.FromArgb(71, 85, 105));
            return;
        }

        var prayer = snapshot.ActivePrayer;
        var timeStr = AppHelpers.FormatTime(prayer.AdhanTime, settings);
        var cdStr = AppHelpers.FormatCountdown(snapshot.Countdown, settings.Appearance.ShowSeconds);
        var phaseLabel = snapshot.IsIqamahPhase ? LocalizationService.Get("Pill.Iqamah", lang) : LocalizationService.Get("Flyout.AdhanHeader", lang);

        // NotifyIcon.Text must be < 64 chars on all Windows versions
        var tooltip = $"{prayer.DisplayName} ({timeStr})\n{phaseLabel}: {cdStr}";
        _notifyIcon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;

        var totalMin = (int)Math.Ceiling(snapshot.Countdown.TotalMinutes);
        var badgeText = totalMin >= 100 ? $"{totalMin / 60}h" : $"{Math.Max(0, totalMin)}";

        var bg = snapshot.Phase switch
        {
            ReminderPhase.PreAdhan => ToDrawingColor(settings.Appearance.PreAdhanColorHex, Color.FromArgb(217, 119, 6)),
            ReminderPhase.WaitingForIqamah => ToDrawingColor(settings.Appearance.IqamahColorHex, Color.FromArgb(5, 150, 105)),
            ReminderPhase.PreIqamah => ToDrawingColor(settings.Appearance.PreIqamahColorHex, Color.FromArgb(220, 38, 38)),
            _ => Color.FromArgb(37, 99, 235)
        };

        UpdateIcon(badgeText, bg);
    }

    /// <summary>Moves the update entry between checking / ready / idle so the state is visible in the menu.</summary>
    public void SetUpdateState(UpdateMenuState state)
    {
        if (_updateState == state) return;
        _updateState = state;
        _updateItem.Text = state switch
        {
            UpdateMenuState.Checking => LocalizationService.Get("Tray.CheckingUpdates", _lastLang),
            UpdateMenuState.Ready => LocalizationService.Get("Tray.UpdateReady", _lastLang),
            _ => LocalizationService.Get("Tray.CheckUpdates", _lastLang),
        };
    }

    private void UpdateIcon(string text, Color bgColor)
    {
        var key = $"{text}_{bgColor.ToArgb()}";
        if (key == _lastBadgeKey) return;
        _lastBadgeKey = key;

        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.Transparent);

            using var brush = new SolidBrush(bgColor);
            using var path = RoundedRect(new Rectangle(1, 1, 30, 30), 7);
            g.FillPath(brush, path);

            var fontSize = text.Length >= 3 ? 11f : 14f;
            using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(text, font, textBrush, new RectangleF(0, 1, 32, 31), sf);
        }

        var hIcon = bmp.GetHicon();
        try
        {
            using var newIcon = Icon.FromHandle(hIcon);
            var old = _notifyIcon.Icon;
            _notifyIcon.Icon = (Icon)newIcon.Clone();
            old?.Dispose();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Color ToDrawingColor(string hex, Color fallback)
    {
        var mc = AppHelpers.ParseColor(hex, System.Windows.Media.Color.FromRgb(fallback.R, fallback.G, fallback.B));
        return Color.FromArgb(mc.A, mc.R, mc.G, mc.B);
    }

    /// <summary>Shows a tray balloon tip (update prompts). Call from the UI thread.</summary>
    public void ShowBalloon(string title, string message)
    {
        _notifyIcon.ShowBalloonTip(15, title, message, System.Windows.Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
