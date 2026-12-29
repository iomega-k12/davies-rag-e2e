using System.Globalization;
using System.Text.Json.Serialization;
using Rag.Api.Users;
using Rag.Core;

namespace Rag.Api.Weather;

/// <summary>Open-Meteo, a free weather service without a key. It only gets the position of a city, nothing about the user.</summary>
/// <param name="http">Program.cs gives it time limits and more attempts.</param>
internal sealed class OpenMeteoClient(HttpClient http) : IWeatherService
{
    public async Task<CurrentWeather> GetAsync(City city, bool fahrenheit, CancellationToken cancel = default)
    {
        // The service converts the temperature. If the model did it, the check would find a figure without a source.
        var address = string.Create(CultureInfo.InvariantCulture,
            $"https://api.open-meteo.com/v1/forecast?latitude={city.Latitude}&longitude={city.Longitude}&current=temperature_2m,relative_humidity_2m,weather_code&temperature_unit={(fahrenheit ? "fahrenheit" : "celsius")}");
        try
        {
            var now = (await http.GetFromJsonAsync<Forecast>(address, cancel))?.Current ?? throw new RagException("The weather service sent no values.");
            return new CurrentWeather(
                (int)Math.Round(now.Temperature), fahrenheit ? PreferenceRules.Fahrenheit : PreferenceRules.Celsius, Describe(now.Code), (int)Math.Round(now.Humidity));
        }
        catch (Exception ex) when (ex is not RagException && !cancel.IsCancellationRequested)
        {
            throw new RagException("The weather service can't be reached.", ex);
        }
    }

    /// <summary>The codes of the World Meteorological Organization, in groups.</summary>
    internal static string Describe(int code) => code switch
    {
        0 => "clear sky",
        1 or 2 => "partly cloudy",
        3 => "overcast",
        45 or 48 => "fog",
        >= 51 and <= 57 => "drizzle",
        61 or 80 => "light rain",
        63 or 66 or 81 => "rain",
        65 or 67 or 82 => "heavy rain",
        (>= 71 and <= 77) or 85 or 86 => "snow",
        >= 95 => "thunderstorm",
        _ => "unknown",
    };

    private sealed record Forecast([property: JsonPropertyName("current")] Values? Current);

    private sealed record Values(
        [property: JsonPropertyName("temperature_2m")] double Temperature,
        [property: JsonPropertyName("relative_humidity_2m")] double Humidity,
        [property: JsonPropertyName("weather_code")] int Code);
}
