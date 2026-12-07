using AwqatSalaat.Helpers;
using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using System.Windows;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// The update action must report itself inside the app: the tray balloon is not a
/// dependable channel (it is silent where the app's notifications are suppressed).
/// </summary>
public class UpdateFeedbackTests
{
    [Theory]
    [InlineData(true, false, UpdateCheckResponse.StartCheck)]
    [InlineData(true, true, UpdateCheckResponse.AlreadyChecking)]
    [InlineData(false, false, UpdateCheckResponse.NotInstalled)]
    [InlineData(false, true, UpdateCheckResponse.NotInstalled)]
    public void EveryClickState_HasItsOwnResponse(bool isInstalled, bool isChecking, UpdateCheckResponse expected)
    {
        Assert.Equal(expected, UpdateService.DecideResponse(isInstalled, isChecking));
    }

    [Theory]
    [InlineData(UpdateCheckResponse.StartCheck)]
    [InlineData(UpdateCheckResponse.NotInstalled)]
    [InlineData(UpdateCheckResponse.AlreadyChecking)]
    public void EveryResponse_HasAUserVisibleMessage_InBothLanguages(UpdateCheckResponse response)
    {
        var key = UpdateService.ResponseMessageKey(response);

        var english = LocalizationService.Get(key, "en");
        var arabic = LocalizationService.Get(key, "ar");

        Assert.NotEqual(key, english);
        Assert.NotEqual(key, arabic);
        Assert.False(string.IsNullOrWhiteSpace(english));
        Assert.False(string.IsNullOrWhiteSpace(arabic));
    }

    [Theory]
    [InlineData("Tray.CheckUpdates")]
    [InlineData("Tray.CheckingUpdates")]
    [InlineData("Tray.UpdateReady")]
    [InlineData("Update.UpToDateDetailed")]
    [InlineData("Update.ReadyDetailed")]
    [InlineData("Update.InstallNow")]
    [InlineData("Update.Later")]
    [InlineData("Update.Ok")]
    public void UpdateStrings_Exist_InBothLanguages(string key)
    {
        Assert.NotEqual(key, LocalizationService.Get(key, "en"));
        Assert.NotEqual(key, LocalizationService.Get(key, "ar"));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("ar")]
    public void OutcomeMessages_NameTheVersionNumber(string lang)
    {
        Assert.Contains("0.2.5", UpdateService.UpToDateMessage("0.2.5", lang));
        Assert.Contains("0.2.6", UpdateService.ReadyMessage("0.2.6", lang));
    }

    [Fact]
    public void UpdateWindow_AcknowledgesTheClick_ThenReportsTheOutcome()
    {
        var failure = Run_STA(() =>
        {
            var window = new UpdateWindow();

            window.ShowChecking();
            Assert.True(window.IsCheckingForTest);
            Assert.Equal(LocalizationService.Get("Update.Checking"), window.MessageForTest);
            Assert.False(window.PrimaryButtonVisibleForTest);

            window.ShowOutcome("Version 0.2.6 is ready to install.", offerInstall: true);
            Assert.False(window.IsCheckingForTest);
            Assert.Equal("Version 0.2.6 is ready to install.", window.MessageForTest);
            Assert.True(window.OffersInstallForTest);
            Assert.True(window.PrimaryButtonVisibleForTest);

            window.ShowOutcome("You are running version 0.2.5. No update is available.", offerInstall: false);
            Assert.False(window.OffersInstallForTest);
            Assert.Equal("You are running version 0.2.5. No update is available.", window.MessageForTest);

            window.Close();
        });

        if (failure is not null) throw failure;
    }

    [Fact]
    public void SettingsGeneralTab_UpdateButton_AsksForACheck()
    {
        var failure = Run_STA(() =>
        {
            // SettingsWindow applies the saved language to the global locale; put it back.
            var originalLocale = LocaleManager.Default.Current;
            try
            {
                using var controller = new AppController();
                var window = new SettingsWindow(controller);

                var button = window.CheckUpdatesButtonForTest;
                var lang = string.IsNullOrWhiteSpace(controller.Settings.DisplayLanguage)
                    ? "en"
                    : controller.Settings.DisplayLanguage;

                Assert.Equal(LocalizationService.Get("Tray.CheckUpdates", lang), button.Content as string);

                // The button belongs to the General tab, not to some other page of the dialog.
                Assert.Same(window.MainTabs.Items[0], FindAncestorTabItem(button));

                var raised = 0;
                window.UpdateCheckRequested += () => raised++;
                button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));

                Assert.Equal(1, raised);
                window.Close();
            }
            finally
            {
                LocaleManager.Default.Current = originalLocale;
            }
        });

        if (failure is not null) throw failure;
    }

    private static System.Windows.Controls.TabItem? FindAncestorTabItem(DependencyObject start)
    {
        // The logical tree: before the window is shown the visual tree is not connected yet.
        var current = start;
        while (current is not null)
        {
            if (current is System.Windows.Controls.TabItem tab) return tab;
            current = System.Windows.LogicalTreeHelper.GetParent(current);
        }
        return null;
    }

    [Fact]
    public void UpdateWindow_ButtonLabels_AreLocalized_NotHardcodedEnglish()
    {
        var failure = Run_STA(() =>
        {
            var original = LocaleManager.Default.Current;
            try
            {
                LocaleManager.Default.Current = "ar";
                var window = new UpdateWindow();
                window.ShowOutcome("الإصدار جاهز", offerInstall: true);

                Assert.Equal(LocalizationService.Get("Update.Later", "ar"), window.LaterButtonContentForTest);
                Assert.Equal(LocalizationService.Get("Update.InstallNow", "ar"), window.PrimaryButtonContentForTest);

                window.Close();
            }
            finally
            {
                LocaleManager.Default.Current = original;
            }
        });

        if (failure is not null) throw failure;
    }

    private static Exception? Run_STA(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        return captured;
    }
}
