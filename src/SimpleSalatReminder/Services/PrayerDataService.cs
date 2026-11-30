using AwqatSalaat.Data;
using AwqatSalaat.Helpers;
using AwqatSalaat.Services;
using AwqatSalaat.Services.AlAdhan;
using AwqatSalaat.Services.Local;
using AwqatSalaat.Services.Methods;
using AwqatSalaat.Services.QCH;
using AwqatSalaat.Services.SalahHour;
using AwqatSalaat.Services.WaktuSolat;
using SimpleSalatReminder.Models;

namespace SimpleSalatReminder.Services;

public sealed class PrayerDataService
{
    public async Task<ServiceData> FetchMonthAsync(AppSettings settings, DateTime targetDate)
    {
        SettingsStore.SyncToCommonSettings(settings);
        IServiceClient client = settings.Service switch
        {
            PrayerTimesService.SalahHour => new SalahHourClient(),
            PrayerTimesService.AlAdhan => new AlAdhanClient(),
            PrayerTimesService.Local => new LocalClient(),
            PrayerTimesService.QCH => new QchClient(),
            PrayerTimesService.WaktuSolat => new WaktuSolatClient(),
            _ => new LocalClient()
        };

        var request = BuildRequest(settings, targetDate, client.SupportMonthlyData);
        var data = await client.GetDataAsync(request);

        if (settings.Service != PrayerTimesService.Local && data?.Times?.Count > 0)
        {
            SettingsStore.SaveCache(data);
        }

        return data ?? new ServiceData();
    }

    private static IRequest BuildRequest(AppSettings settings, DateTime date, bool getEntireMonth)
    {
        RequestBase request = settings.Service switch
        {
            PrayerTimesService.SalahHour => new SalahHourRequest
            {
                CountryCode = settings.CountryCode,
                ZipCode = settings.ZipCode,
                TimeZone = settings.LocationDetection != LocationDetectionMode.ByCountryCode
                    && TimeZoneConverter.TZConvert.TryWindowsToIana(TimeZoneInfo.Local.Id, out var iana)
                    ? iana
                    : null
            },
            PrayerTimesService.AlAdhan => new AlAdhanRequest
            {
                Country = settings.CountryCode,
                City = settings.City
            },
            PrayerTimesService.QCH => new QchRequest
            {
                CityId = settings.QchCity
            },
            PrayerTimesService.WaktuSolat => new WaktuSolatRequest(),
            _ => new LocalRequest()
        };

        request.Date = date;
        request.GetEntireMonth = getEntireMonth && settings.Service != PrayerTimesService.QCH;
        request.Method = CalculationMethod.AvailableMethods.FirstOrDefault(m => string.Equals(m.Id, settings.CalculationMethodId, StringComparison.OrdinalIgnoreCase))
                         ?? CalculationMethod.AvailableMethods.First(m => m.Id == "MAKKAH");
        request.JuristicSchool = settings.School;
        request.HighLatitudeMethod = settings.HighLatitudeMethod;

        if (settings.LocationDetection != LocationDetectionMode.ByCountryCode)
        {
            request.Latitude = settings.Latitude;
            request.Longitude = settings.Longitude;
            request.UseCoordinates = true;
        }

        return request;
    }
}
