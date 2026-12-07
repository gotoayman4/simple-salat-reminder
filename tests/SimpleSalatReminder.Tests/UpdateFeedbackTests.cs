using SimpleSalatReminder.Services;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// The tray's update action must always answer the user: a click that produces
/// no visible response reads as "the button is broken".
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
    public void UpdateMenuLabels_Exist_InBothLanguages(string key)
    {
        Assert.NotEqual(key, LocalizationService.Get(key, "en"));
        Assert.NotEqual(key, LocalizationService.Get(key, "ar"));
    }
}
