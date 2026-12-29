using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Rag.Api.Users;

/// <summary>The eight fields of the Preferences screen. Null means "not set".</summary>
public sealed record UserPreferences(
    [property: Description("How the user wants to be called")] string? DisplayName = null,
    [property: Description("Pune, Mumbai, Bangalore, Hyderabad or New Delhi")] string? HomeCity = null,
    [property: Description("C or F")] string? TemperatureUnit = null,
    [property: Description("brief or detailed")] string? ResponseStyle = null,
    [property: Description("For example \"English, Hindi\". Stored only: answers are always in English")] string? Languages = null,
    string? Food = null,
    string? Travel = null,
    string? Stay = null)
{
    public static UserPreferences Empty { get; } = new();

    [JsonIgnore]
    public bool UsesFahrenheit => TemperatureUnit == PreferenceRules.Fahrenheit;
}
