using AwqatSalaat.Helpers;
using SimpleSalatReminder.Services;
using System.Windows;

namespace SimpleSalatReminder.Views;

/// <summary>
/// The app's own update prompt. The tray balloon is not a dependable channel -
/// it is silent on machines where the app's notifications are suppressed, and it
/// expires on its own - so the update flow reports itself inside the app.
/// </summary>
public sealed partial class UpdateWindow : Window
{
    private bool _installOffered;
    private bool _checking;

    public UpdateWindow()
    {
        InitializeComponent();

        var code = LocaleManager.Default.Current;
        var rtl = LocalizationService.IsRtl(code);
        FlowDirection = rtl ? System.Windows.FlowDirection.RightToLeft : System.Windows.FlowDirection.LeftToRight;
        Title = LocalizationService.Get("Update.Title", code);
        LaterBtn.Content = LocalizationService.Get("Update.Later", code);
        PrimaryBtn.Content = LocalizationService.Get("Update.Ok", code);

        // Mirror the button row for RTL: the gap and the aligned edge follow the text direction.
        LaterBtn.Margin = rtl ? new Thickness(0, 0, 0, 0) : new Thickness(0, 0, 10, 0);
        PrimaryBtn.Margin = rtl ? new Thickness(10, 0, 0, 0) : new Thickness(0, 0, 0, 0);
        ButtonsPanel.HorizontalAlignment = rtl
            ? System.Windows.HorizontalAlignment.Left
            : System.Windows.HorizontalAlignment.Right;
    }

    /// <summary>Raised when the user asks to install the downloaded update now.</summary>
    public event Action? InstallRequested;

    /// <summary>Acknowledges the click: the check itself takes seconds.</summary>
    public void ShowChecking()
    {
        _installOffered = false;
        _checking = true;
        MessageText.Text = LocalizationService.Get("Update.Checking");
        LaterBtn.Visibility = Visibility.Collapsed;
        PrimaryBtn.Visibility = Visibility.Collapsed;
    }

    /// <summary>Shows the outcome of the check.</summary>
    public void ShowOutcome(string message, bool offerInstall)
    {
        _installOffered = offerInstall;
        _checking = false;
        MessageText.Text = message;
        LaterBtn.Visibility = offerInstall ? Visibility.Visible : Visibility.Collapsed;
        PrimaryBtn.Visibility = Visibility.Visible;
        PrimaryBtn.Content = LocalizationService.Get(offerInstall ? "Update.InstallNow" : "Update.Ok");
    }

    /// <summary>
    /// Shows the window without taking focus. Used for a background check that
    /// found an update: the user must be told, but not interrupted.
    /// </summary>
    public void ShowPassive()
    {
        ShowActivated = false;
        if (!IsVisible) Show();
    }

    internal string MessageForTest => MessageText.Text;
    internal bool OffersInstallForTest => _installOffered;
    internal bool IsCheckingForTest => _checking;
    internal bool PrimaryButtonVisibleForTest => PrimaryBtn.Visibility == Visibility.Visible;
    internal string LaterButtonContentForTest => LaterBtn.Content as string ?? string.Empty;
    internal string PrimaryButtonContentForTest => PrimaryBtn.Content as string ?? string.Empty;

    private void PrimaryBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_installOffered)
        {
            InstallRequested?.Invoke();
            return;
        }

        Close();
    }

    private void LaterBtn_Click(object sender, RoutedEventArgs e) => Close();
}
