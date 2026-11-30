using AwqatSalaat.Data;
using AwqatSalaat.Services.Methods;
using AwqatSalaat.Services.Nominatim;
using Newtonsoft.Json;
using SimpleSalatReminder.Models;
using SimpleSalatReminder.Services;
using SimpleSalatReminder.Views;
using Xunit;

namespace SimpleSalatReminder.Tests;

public class LocationSettingsTests
{
    [Fact]
    public void AppSettings_Defaults_MatchQatarDohaQchReference()
    {
        var defaults = new AppSettings();

        Assert.Equal("QA", defaults.CountryCode);
        Assert.Equal("Doha", defaults.City);
        Assert.Equal(25.3108807m, defaults.Latitude);
        Assert.Equal(51.5081812m, defaults.Longitude);
        Assert.Equal(PrayerTimesService.QCH, defaults.Service);
        Assert.Equal(3, defaults.QchCity);
        Assert.Equal("QATAR", defaults.CalculationMethodId);
        Assert.Equal(School.Standard, defaults.School);
        Assert.Equal(HighLatitudeMethod.Default, defaults.HighLatitudeMethod);
    }

    [Fact]
    public void ExtractCityName_PrefersCityOverSuburbInDisplayName()
    {
        const string json = """
        {
          "lat": "25.2854",
          "lon": "51.5310",
          "display_name": "Al Sadd, Doha, Qatar",
          "address": {
            "city": "Doha",
            "state": "Doha",
            "country": "Qatar",
            "country_code": "qa"
          }
        }
        """;

        var place = JsonConvert.DeserializeObject<Place>(json);
        Assert.NotNull(place);

        Assert.Equal("Doha", LocationLookupService.ExtractCityName(place));

        var options = LocationLookupService.ExtractCityOptions(place);
        Assert.Contains("Doha", options);
        Assert.Contains("Al Sadd", options);
        Assert.Contains("Al Wakrah", options);
        Assert.Equal(options.Count, options.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void SettingsWindow_HasFourTabs_AndPopulatesCityAndQchOptions()
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var controller = new AppController();
                var window = new SettingsWindow(controller);

                Assert.Equal(4, window.MainTabs.Items.Count);
                Assert.True(window.CityBox.Items.Count > 1);
                Assert.True(window.QchCityBox.Items.Count >= 6);

                window.Close();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null) throw captured;
    }

    [Theory]
    [InlineData("DZ", "ALGERIA")]
    [InlineData("dz", "ALGERIA")]
    [InlineData("QA", "QATAR")]
    [InlineData("JO", "JORDAN")]
    [InlineData("SA", "MAKKAH")]
    [InlineData("EG", "EGYPT")]
    [InlineData("TR", "TURKEY")]
    [InlineData("AE", "DUBAI")]
    [InlineData("KW", "KUWAIT")]
    [InlineData("MA", "MOROCCO")]
    [InlineData("TN", "TUNISIA")]
    [InlineData("MY", "JAKIM")]
    [InlineData("SG", "SINGAPORE")]
    [InlineData("ID", "KEMENAG")]
    [InlineData("US", "ISNA")]
    [InlineData("CA", "ISNA")]
    [InlineData("FR", "FRANCE")]
    [InlineData("DE", "GERMANY")]
    [InlineData("RU", "RUSSIA")]
    [InlineData("PT", "PORTUGAL")]
    [InlineData("PK", "KARACHI")]
    [InlineData("IN", "KARACHI")]
    [InlineData("BD", "KARACHI")]
    [InlineData("AF", "KARACHI")]
    [InlineData("BH", "GULF")]
    [InlineData("OM", "GULF")]
    [InlineData("JP", "MAKKAH")]
    [InlineData("GB", "MAKKAH")]
    [InlineData("", "MAKKAH")]
    [InlineData(null, "MAKKAH")]
    public void SuggestMethodForCountry_MapsKnownCountriesAndFallsBackToMakkah(string? countryCode, string expectedMethodId)
    {
        var methodId = LocationLookupService.SuggestMethodForCountry(countryCode);
        Assert.Equal(expectedMethodId, methodId);
        Assert.Contains(CalculationMethod.AvailableMethods, m => m.Id == methodId);
    }

    [Fact]
    public void SuggestMethodForCountry_CoversEveryCountrySpecificCalculationMethod()
    {
        var coveredMethodIds = AwqatSalaat.Helpers.CountriesProvider.GetCountries()
            .Select(c => LocationLookupService.SuggestMethodForCountry(c.Code))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var method in CalculationMethod.AvailableMethods.Where(m => m.Id != "MWL"))
        {
            Assert.Contains(method.Id, coveredMethodIds);
        }
    }

    [Theory]
    [InlineData("Qatar", "QATAR")]
    [InlineData("Makkah", "MAKKAH")]
    [InlineData("Algeria", "ALGERIA")]
    [InlineData("unknown", "MAKKAH")]
    [InlineData(null, "MAKKAH")]
    public void NormalizeMethodId_ResolvesCanonicalIdOrMakkah(string? raw, string expected)
    {
        Assert.Equal(expected, LocationLookupService.NormalizeMethodId(raw));
    }

    [Fact]
    public void LocalizationService_HasArabicAndEnglishLabelsForAllMethods()
    {
        foreach (var method in CalculationMethod.AvailableMethods)
        {
            var key = $"Method.{method.Id}";
            var en = LocalizationService.Get(key, "en");
            var ar = LocalizationService.Get(key, "ar");

            Assert.NotEqual(key, en);
            Assert.NotEqual(key, ar);
            Assert.False(string.IsNullOrWhiteSpace(en));
            Assert.False(string.IsNullOrWhiteSpace(ar));
        }
    }

    [Fact]
    public void SettingsWindow_MethodBox_LocalizesAndUpdatesWithCountry()
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var controller = new AppController();
                var window = new SettingsWindow(controller);

                Assert.Equal(CalculationMethod.AvailableMethods.Count, window.MethodBox.Items.Count);

                window.CountryBox.SelectedValue = "DZ";
                Assert.Equal("ALGERIA", window.MethodBox.SelectedValue);

                window.CountryBox.SelectedValue = "JO";
                Assert.Equal("JORDAN", window.MethodBox.SelectedValue);

                window.CountryBox.SelectedValue = "JP";
                Assert.Equal("MAKKAH", window.MethodBox.SelectedValue);

                window.LanguageBox.SelectedValue = "ar";
                Assert.Equal("MAKKAH", window.MethodBox.SelectedValue);
                Assert.Contains(
                    window.MethodBox.Items.Cast<object>().Select(x => x.GetType().GetProperty("Label")?.GetValue(x)?.ToString()),
                    label => label == LocalizationService.Get("Method.MAKKAH", "ar"));

                window.Close();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null) throw captured;
    }

    [Fact]
    public void EnsureNextDayFallback_SingleDayScheduleAfterIsha_ResolvesTomorrowFajr()
    {
        var today = new DateTime(2026, 11, 30);
        var times = new Dictionary<DateTime, PrayerTimes>
        {
            [today] = new PrayerTimes(new Dictionary<string, DateTime>
            {
                ["Fajr"] = today.AddHours(4).AddMinutes(40),
                ["Shuruq"] = today.AddHours(6).AddMinutes(1),
                ["Dhuhr"] = today.AddHours(11).AddMinutes(23),
                ["Asr"] = today.AddHours(14).AddMinutes(24),
                ["Maghrib"] = today.AddHours(16).AddMinutes(45),
                ["Isha"] = today.AddHours(18).AddMinutes(15)
            })
        };

        AppController.EnsureNextDayFallback(times, today);

        var engine = new PrayerReminderEngine(new AppSettings());
        engine.SetSchedule(times);

        var (snapshot, _) = engine.Evaluate(today.AddHours(19).AddMinutes(16), raiseEvents: false);

        Assert.NotNull(snapshot.ActivePrayer);
        Assert.Equal("Fajr", snapshot.ActivePrayer!.Key);
        Assert.Equal(today.AddDays(1), snapshot.DisplayedDate);
        Assert.True(snapshot.Countdown > TimeSpan.Zero);
    }
}
