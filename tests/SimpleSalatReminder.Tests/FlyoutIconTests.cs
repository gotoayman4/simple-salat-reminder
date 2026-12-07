using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using System.Windows.Shapes;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// The flyout's icon buttons must be vector glyphs: the emoji code points
/// (U+21BB, U+2699) render as dithered colour-font blobs on the button chrome.
/// They must also carry accessible names, because a glyph is not a label.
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
