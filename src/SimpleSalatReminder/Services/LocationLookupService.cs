using AwqatSalaat.Services.Nominatim;
using System.Net.Http;
using System.Text.Json;

namespace SimpleSalatReminder.Services;

public sealed record DetectedLocation(string CountryCode, string City, decimal Latitude, decimal Longitude, string DisplayName);

public static class LocationLookupService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

    public static async Task<DetectedLocation?> AutoDetectAsync(CancellationToken ct = default)
    {
        // 1. Try Windows Geolocation first
        try
        {
            var locator = new Windows.Devices.Geolocation.Geolocator { DesiredAccuracyInMeters = 5000 };
            var pos = await locator.GetGeopositionAsync().AsTask(ct);
            var lat = (decimal)pos.Coordinate.Point.Position.Latitude;
            var lon = (decimal)pos.Coordinate.Point.Position.Longitude;

            var rev = await NominatimClient.Reverse(lat, lon, ct);
            var cc = rev?.Address?.CountryCode?.ToUpperInvariant() ?? "";
            var city = rev?.DisplayName?.Split(',')[0].Trim() ?? "";
            return new DetectedLocation(cc, city, Math.Round(lat, 4), Math.Round(lon, 4), rev?.DisplayName ?? $"{lat:0.####}, {lon:0.####}");
        }
        catch
        {
            // Fall back to IP geolocation if Windows Location Services is disabled
        }

        // 2. Fallback: IP-based geolocation (no API key required)
        try
        {
            var json = await Http.GetStringAsync("http://ip-api.com/json/?fields=status,countryCode,city,lat,lon", ct);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("status", out var st) && st.GetString() == "success")
            {
                var cc = root.GetProperty("countryCode").GetString()?.ToUpperInvariant() ?? "";
                var city = root.GetProperty("city").GetString() ?? "";
                var lat = root.GetProperty("lat").GetDecimal();
                var lon = root.GetProperty("lon").GetDecimal();
                return new DetectedLocation(cc, city, Math.Round(lat, 4), Math.Round(lon, 4), $"{city}, {cc}");
            }
        }
        catch
        {
        }

        return null;
    }

    public static async Task<Place[]> SearchCitiesAsync(string query, string? countryCode = null, CancellationToken ct = default)
    {
        var q = string.IsNullOrWhiteSpace(countryCode) ? query : $"{query}, {countryCode}";
        return await NominatimClient.Search(q, ct) ?? Array.Empty<Place>();
    }

    public static string SuggestMethodForCountry(string? countryCode) => (countryCode ?? "").ToUpperInvariant() switch
    {
        "SA" => "Makkah",
        "EG" => "Egypt",
        "TR" => "Turkey",
        "AE" => "Dubai",
        "KW" => "Kuwait",
        "QA" => "Qatar",
        "JO" => "Jordan",
        "MA" => "Morocco",
        "DZ" => "Algeria",
        "TN" => "Tunisia",
        "MY" => "Jakim",
        "SG" => "Singapore",
        "ID" => "Kemenag",
        "US" or "CA" => "ISNA",
        "FR" => "France",
        "DE" => "Germany",
        "RU" => "Russia",
        "PT" => "Portugal",
        "PK" or "IN" or "BD" => "Karachi",
        _ => "MWL"
    };
}
