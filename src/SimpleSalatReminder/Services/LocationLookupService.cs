using AwqatSalaat.Helpers;
using AwqatSalaat.Services.Methods;
using AwqatSalaat.Services.Nominatim;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SimpleSalatReminder.Services;

public sealed record DetectedLocation(
    string CountryCode,
    string City,
    decimal Latitude,
    decimal Longitude,
    string DisplayName,
    IReadOnlyList<string> CityOptions);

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
            var city = ExtractCityName(rev);
            var options = ExtractCityOptions(rev, cc);
            return new DetectedLocation(cc, city, Math.Round(lat, 4), Math.Round(lon, 4), rev?.DisplayName ?? $"{lat:0.####}, {lon:0.####}", options);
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
                var options = MergeCityOptions([city], GetSuggestedCitiesForCountry(cc));
                return new DetectedLocation(cc, city, Math.Round(lat, 4), Math.Round(lon, 4), $"{city}, {cc}", options);
            }
        }
        catch
        {
        }

        return null;
    }

    public static string ExtractCityName(Place? place)
    {
        if (place is null) return string.Empty;

        var fromAddress = place.Address?.City;
        if (!string.IsNullOrWhiteSpace(fromAddress)) return fromAddress.Trim();

        var fromState = place.Address?.State;
        if (!string.IsNullOrWhiteSpace(fromState)) return fromState.Trim();

        return place.DisplayName?.Split(',')[0].Trim() ?? string.Empty;
    }

    public static IReadOnlyList<string> ExtractCityOptions(Place? place, string? countryCode = null)
    {
        var addr = place?.Address;
        var firstSegment = place?.DisplayName?.Split(',')[0].Trim();

        var fromPlace = new[]
        {
            addr?.City,
            addr?.Town,
            addr?.Municipality,
            addr?.County,
            addr?.Province,
            addr?.State,
            addr?.Village,
            firstSegment
        };

        var cc = countryCode ?? addr?.CountryCode;
        return MergeCityOptions(fromPlace, GetSuggestedCitiesForCountry(cc));
    }

    public static IReadOnlyList<string> GetSuggestedCitiesForCountry(string? countryCode) => (countryCode ?? "").ToUpperInvariant() switch
    {
        "QA" => ["Doha", "Al Rayyan", "Al Wakrah", "Al Khor", "Lusail", "Dukhan", "Mesaieed", "Madinat ash Shamal", "Umm Salal"],
        "SA" => ["Makkah", "Madinah", "Riyadh", "Jeddah", "Dammam", "Khobar", "Taif", "Abha", "Tabuk"],
        "AE" => ["Dubai", "Abu Dhabi", "Sharjah", "Ajman", "Al Ain", "Ras Al Khaimah", "Fujairah"],
        "KW" => ["Kuwait City", "Hawalli", "Salmiya", "Al Ahmadi", "Al Jahra", "Farwaniya"],
        "BH" => ["Manama", "Muharraq", "Riffa", "Isa Town", "Hamad Town"],
        "OM" => ["Muscat", "Salalah", "Sohar", "Nizwa", "Sur"],
        "EG" => ["Cairo", "Alexandria", "Giza", "Shubra El Kheima", "Port Said", "Suez", "Mansoura", "Luxor", "Aswan"],
        "JO" => ["Amman", "Zarqa", "Irbid", "Aqaba", "Madaba"],
        "TR" => ["Istanbul", "Ankara", "Izmir", "Bursa", "Antalya", "Konya", "Gaziantep"],
        "MA" => ["Casablanca", "Rabat", "Fes", "Marrakesh", "Tangier", "Agadir"],
        "DZ" => ["Algiers", "Oran", "Constantine", "Annaba", "Blida"],
        "TN" => ["Tunis", "Sfax", "Sousse", "Kairouan", "Bizerte"],
        "MY" => ["Kuala Lumpur", "George Town", "Johor Bahru", "Ipoh", "Shah Alam", "Putrajaya"],
        "SG" => ["Singapore"],
        "ID" => ["Jakarta", "Surabaya", "Bandung", "Medan", "Semarang", "Yogyakarta"],
        "PK" => ["Karachi", "Lahore", "Islamabad", "Rawalpindi", "Faisalabad", "Peshawar", "Multan"],
        "IN" => ["New Delhi", "Mumbai", "Hyderabad", "Bengaluru", "Chennai", "Kolkata", "Lucknow"],
        "BD" => ["Dhaka", "Chittagong", "Khulna", "Sylhet", "Rajshahi"],
        "GB" => ["London", "Birmingham", "Manchester", "Leeds", "Glasgow", "Bradford", "Leicester"],
        "US" => ["New York", "Los Angeles", "Chicago", "Houston", "Dallas", "Detroit", "Washington", "Philadelphia"],
        "CA" => ["Toronto", "Montreal", "Vancouver", "Ottawa", "Calgary", "Edmonton"],
        "FR" => ["Paris", "Marseille", "Lyon", "Toulouse", "Nice", "Lille"],
        "DE" => ["Berlin", "Munich", "Frankfurt", "Hamburg", "Cologne", "Stuttgart"],
        _ => Array.Empty<string>()
    };

    private static IReadOnlyList<string> MergeCityOptions(IEnumerable<string?> primary, IEnumerable<string?> secondary)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<string>();

        foreach (var item in primary.Concat(secondary))
        {
            var trimmed = item?.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) && seen.Add(trimmed))
            {
                list.Add(trimmed);
            }
        }

        return list;
    }

    public static async Task<Place[]> SearchCitiesAsync(string query, string? countryCode = null, CancellationToken ct = default)
    {
        var q = string.IsNullOrWhiteSpace(countryCode) ? query : $"{query}, {countryCode}";
        return await NominatimClient.Search(q, ct) ?? Array.Empty<Place>();
    }

    public static string SuggestMethodForCountry(string? countryCode)
    {
        var cc = (countryCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(cc)) return "MAKKAH";

        var explicitMatch = cc switch
        {
            "SA" => "MAKKAH",
            "EG" => "EGYPT",
            "TR" => "TURKEY",
            "AE" => "DUBAI",
            "KW" => "KUWAIT",
            "QA" => "QATAR",
            "JO" => "JORDAN",
            "MA" => "MOROCCO",
            "DZ" => "ALGERIA",
            "TN" => "TUNISIA",
            "MY" => "JAKIM",
            "SG" => "SINGAPORE",
            "ID" => "KEMENAG",
            "US" or "CA" => "ISNA",
            "FR" => "FRANCE",
            "DE" => "GERMANY",
            "RU" => "RUSSIA",
            "PT" => "PORTUGAL",
            "PK" or "IN" or "BD" or "AF" => "KARACHI",
            "BH" or "OM" => "GULF",
            _ => null
        };

        if (explicitMatch is not null) return explicitMatch;

        var countryName = CountriesProvider.GetCountries()
            .FirstOrDefault(c => string.Equals(c.Code, cc, StringComparison.OrdinalIgnoreCase))
            ?.Name;

        if (!string.IsNullOrWhiteSpace(countryName))
        {
            var pattern = $@"\b{Regex.Escape(countryName.Trim())}\b";
            var nameMatch = CalculationMethod.AvailableMethods
                .FirstOrDefault(m => m.Id is not ("MWL" or "GULF" or "MAKKAH")
                    && (Regex.IsMatch(m.Name, pattern, RegexOptions.IgnoreCase)
                        || string.Equals(m.Id, countryName.Trim(), StringComparison.OrdinalIgnoreCase)));

            if (nameMatch is not null) return nameMatch.Id;
        }

        return "MAKKAH";
    }

    public static string NormalizeMethodId(string? methodId)
    {
        if (string.IsNullOrWhiteSpace(methodId)) return "MAKKAH";
        var match = AwqatSalaat.Services.Methods.CalculationMethod.AvailableMethods
            .FirstOrDefault(m => string.Equals(m.Id, methodId.Trim(), StringComparison.OrdinalIgnoreCase));
        return match?.Id ?? "MAKKAH";
    }
}
