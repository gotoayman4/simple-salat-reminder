using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using System.IO;
using System.Windows;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// Guards the Settings window's sound-picker and alert-color UX:
/// the built-in sound catalog must resolve stored paths back-compatibly,
/// every catalogued file must actually ship, and the window must instantiate
/// (XAML parse + populate + localization) in both UI directions.
/// </summary>
public class SettingsWindowSmokeTests
{
    [Fact]
    public void BuiltInCatalog_ContainsAtLeastTenShortSounds_AllShipped()
    {
        Assert.True(NotificationSounds.BuiltIn.Count >= 10,
            $"Expected at least 10 built-in sounds, found {NotificationSounds.BuiltIn.Count}");

        foreach (var entry in NotificationSounds.BuiltIn)
        {
            var absolute = AwqatSalaat.Helpers.FileHelper.AbsolutePath(entry.RelativePath);
            Assert.NotNull(absolute);
            Assert.True(File.Exists(absolute), $"Built-in sound missing from output: {entry.RelativePath}");
        }
    }

    [Fact]
    public void FindByPath_MatchesStoredRelativeAndAbsoluteBuiltInPaths()
    {
        var birds = NotificationSounds.FindByPath(@"Sounds\birds_chirping.mp3");
        Assert.NotNull(birds);
        Assert.Equal("BirdsChirping", birds.Key);

        // Users who once browsed to a shipped file as an absolute path keep their built-in pick
        var entry = NotificationSounds.BuiltIn.Single(e => e.Key == "SoftFlute");
        var absolute = AwqatSalaat.Helpers.FileHelper.AbsolutePath(entry.RelativePath);
        Assert.Same(entry, NotificationSounds.FindByPath(absolute));

        // Anything else stays a custom file
        Assert.Null(NotificationSounds.FindByPath(@"C:\My Sounds\my_adhan.mp3"));
        Assert.Null(NotificationSounds.FindByPath(""));
        Assert.Null(NotificationSounds.FindByPath(null));
    }

    [Fact]
    public void SettingsWindow_InstantiatesAndRelocalizes_InBothDirections()
    {
        var failure = Run_STA(() =>
        {
            using var controller = new AppController();
            var window = new SettingsWindow(controller);

            // Sound pickers: 11 built-ins + "Custom file..." option
            Assert.Equal(NotificationSounds.BuiltIn.Count + 1, window.GetSoundOptionCountForTest("PreAdhan"));
            Assert.Equal(NotificationSounds.BuiltIn.Count + 1, window.GetSoundOptionCountForTest("Iqamah"));

            // Relocalization (Arabic = RTL) must not break the populated state
            window.ApplyLanguageForTest("ar");
            Assert.Equal(System.Windows.FlowDirection.RightToLeft, window.FlowDirection);
            Assert.Equal(NotificationSounds.BuiltIn.Count + 1, window.GetSoundOptionCountForTest("PreAdhan"));

            window.ApplyLanguageForTest("en");
            Assert.Equal(System.Windows.FlowDirection.LeftToRight, window.FlowDirection);

            window.Close();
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
