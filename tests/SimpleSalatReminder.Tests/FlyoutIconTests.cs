using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using MediaBrush = System.Windows.Media.Brush;
using MediaSolidColorBrush = System.Windows.Media.SolidColorBrush;
using MediaColor = System.Windows.Media.Color;
using System.Windows.Shapes;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// The flyout's icon buttons must be vector glyphs: the emoji code points
/// (U+21BB, U+2699) render as dithered colour-font blobs on the button chrome.
/// A glyph is not a label, so the buttons carry accessible names, and the
/// glyph must contrast with the button it sits on. The refresh action must
/// report itself on the panel, because a refresh that returns the same times
/// otherwise changes nothing on screen and reads as a dead button.
/// </summary>
public class FlyoutIconTests
{
    [Fact]
    public void FlyoutIconButtons_UseVectorGlyphs_AndCarryAccessibleNames()
    {
        var failure = Run_STA(() =>
        {
            using var controller = new AppController();
            var flyout = new PrayersFlyoutWindow(controller);
            flyout.RefreshView();

            // A colour-font emoji renders as a dithered blob on the button chrome.
            Assert.IsType<Path>(flyout.RefreshButtonContentForTest);
            Assert.IsType<Path>(flyout.SettingsButtonContentForTest);

            Assert.False(string.IsNullOrWhiteSpace(flyout.RefreshButtonNameForTest));
            Assert.False(string.IsNullOrWhiteSpace(flyout.SettingsButtonNameForTest));

            flyout.Close();
        });

        if (failure is not null) throw failure;
    }

    [Fact]
    public void IconGlyphs_StayReadableOnTheirOwnButton()
    {
        var failure = Run_STA(() =>
        {
            using var controller = new AppController();
            var flyout = new PrayersFlyoutWindow(controller);
            flyout.RefreshView();

            AssertReadable("refresh", flyout.RefreshIconFillForTest, flyout.RefreshButtonBackgroundForTest);
            AssertReadable("settings", flyout.SettingsIconFillForTest, flyout.SettingsButtonBackgroundForTest);

            flyout.Close();
        });

        if (failure is not null) throw failure;
    }

    [Fact]
    public void Refresh_ReportsItselfOnThePanel()
    {
        var failure = Run_STA(() =>
        {
            using var controller = new AppController();
            var flyout = new PrayersFlyoutWindow(controller);
            flyout.RefreshView();
            var before = flyout.BannerSubtitleForTest;

            flyout.MarkRefreshedForTest();

            // The panel answers in the user's language, whatever the global locale is.
            Assert.Equal(
                LocalizationService.Get("Flyout.Updated", controller.Settings.DisplayLanguage),
                flyout.BannerSubtitleForTest);
            Assert.NotEqual(before, flyout.BannerSubtitleForTest);

            flyout.Close();
        });

        if (failure is not null) throw failure;
    }

    private static void AssertReadable(string which, MediaBrush fill, MediaBrush? background)
    {
        var fillColor = Assert.IsType<MediaSolidColorBrush>(fill).Color;

        // The buttons keep the default theme chrome, which is light whatever the card
        // theme is, so the glyph has to stay dark to be seen on it.
        Assert.True(RelativeLuminance(fillColor) < 0.2,
            $"{which} icon fill {fillColor} is too light to read on the light button chrome");

        if (background is MediaSolidColorBrush solid)
        {
            var ratio = ContrastRatio(fillColor, solid.Color);
            Assert.True(ratio >= 3.0,
                $"{which} icon fill {fillColor} has only {ratio:0.00}:1 contrast against its button {solid.Color}");
        }
    }

    private static double RelativeLuminance(MediaColor c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static double ContrastRatio(MediaColor a, MediaColor b)
    {
        var la = RelativeLuminance(a);
        var lb = RelativeLuminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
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


