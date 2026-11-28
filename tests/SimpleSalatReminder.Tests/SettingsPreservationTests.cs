using AwqatSalaat.Data;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

namespace SimpleSalatReminder.Tests;

/// <summary>
/// Guards the promise that installing or auto-updating never erases user data.
/// Velopack owns and recreates %LocalAppData%\SimpleSalatReminder on every
/// install/overwrite, so all user data must live in Roaming — and a settings
/// roundtrip (what an update restart effectively does) must preserve every
/// customized value, while newer app versions may only ADD defaults, never
/// overwrite saved ones.
/// </summary>
public class SettingsPreservationTests
{
    [Fact]
    public void UserDataDir_IsInRoaming_OutsideVelopackInstallRoot()
    {
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.StartsWith(roaming, SettingsStore.AppDataDir, StringComparison.OrdinalIgnoreCase);
        Assert.False(SettingsStore.AppDataDir.StartsWith(localAppData, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SettingsRoundtrip_PreservesCustomIqamahMinutesAndOtherCustomizations()
    {
        var original = new AppSettings();
        original.GetPrayer(nameof(PrayerTimes.Fajr)).IqamahMinutesAfterAdhan = 33;
        original.GetPrayer(nameof(PrayerTimes.Dhuhr)).IqamahMinutesAfterAdhan = 27;
        original.GetPrayer(nameof(PrayerTimes.Maghrib)).EnableIqamah = false;
        original.GetPrayer(nameof(PrayerTimes.Asr)).TimeAdjustmentMinutes = -7;
        original.GlobalPreIqamahMinutes = 5;
        original.Appearance.ShowSeconds = false;
        original.Appearance.Anchor = PillAnchor.TopLeft;
        original.Appearance.FontSize = 14.5;

        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var json = JsonSerializer.Serialize(original, options);
        var loaded = JsonSerializer.Deserialize<AppSettings>(json, options)!;

        Assert.Equal(33, loaded.GetPrayer(nameof(PrayerTimes.Fajr)).IqamahMinutesAfterAdhan);
        Assert.Equal(27, loaded.GetPrayer(nameof(PrayerTimes.Dhuhr)).IqamahMinutesAfterAdhan);
        Assert.False(loaded.GetPrayer(nameof(PrayerTimes.Maghrib)).EnableIqamah);
        Assert.Equal(-7, loaded.GetPrayer(nameof(PrayerTimes.Asr)).TimeAdjustmentMinutes);
        Assert.Equal(5, loaded.GlobalPreIqamahMinutes);
        Assert.False(loaded.Appearance.ShowSeconds);
        Assert.Equal(PillAnchor.TopLeft, loaded.Appearance.Anchor);
        Assert.Equal(14.5, loaded.Appearance.FontSize);
    }

    [Fact]
    public void LoadingOlderSettingsJson_FillsMissingDefaults_WithoutTouchingSavedValues()
    {
        // Simulates a settings.json written by an older app version: pre-0.2.0
        // Iqamah defaults and no Appearance section at all.
        const string oldJson = """
            {
              "Prayers": {
                "Fajr": { "IqamahMinutesAfterAdhan": 25 },
                "Dhuhr": { "IqamahMinutesAfterAdhan": 20 }
              }
            }
            """;

        var loaded = JsonSerializer.Deserialize<AppSettings>(oldJson,
            new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } })!;
        foreach (var def in AppSettings.CreateDefaultPrayerConfigs())
        {
            loaded.Prayers.TryAdd(def.Key, def.Value);
        }
        loaded.Appearance ??= new AppearanceSettings();

        // Saved custom values survive untouched...
        Assert.Equal(25, loaded.GetPrayer(nameof(PrayerTimes.Fajr)).IqamahMinutesAfterAdhan);
        Assert.Equal(20, loaded.GetPrayer(nameof(PrayerTimes.Dhuhr)).IqamahMinutesAfterAdhan);
        // ...missing prayers are filled with the current defaults...
        Assert.Equal(10, loaded.GetPrayer(nameof(PrayerTimes.Maghrib)).IqamahMinutesAfterAdhan);
        Assert.Equal(20, loaded.GetPrayer(nameof(PrayerTimes.Isha)).IqamahMinutesAfterAdhan);
        // ...and absent sections fall back to defaults instead of null.
        Assert.True(loaded.Appearance.ShowSeconds);
        Assert.Equal(PillAnchor.BottomRight, loaded.Appearance.Anchor);
    }
}
