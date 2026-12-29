using Rag.Api.Weather;

namespace Rag.Api.Users;

/// <summary>Decides which values may be saved. The Preferences screen and the assistant's tool use the same rules.</summary>
internal static class PreferenceRules
{
    public const string Celsius = "C";
    public const string Fahrenheit = "F";
    public const string Brief = "brief";
    public const string Detailed = "detailed";

    private const int LongestName = 50;
    private const int LongestText = 100;

    /// <summary>Changes the value into its standard form, for example "fahrenheit" into "F".</summary>
    /// <returns>The value to save, or what is wrong with it. An empty text clears the preference.</returns>
    public static (string? Value, string? Problem) Check(PreferenceName name, string? value)
    {
        value = value?.Trim();
        if (string.IsNullOrEmpty(value))
            return (null, null);

        return name switch
        {
            PreferenceName.HomeCity => City.Find(value) is { } city ? (city.Name, null) : (null, $"Choose one of these cities: {City.Names}."),
            PreferenceName.TemperatureUnit => value.TrimStart('°').ToUpperInvariant() switch
            {
                "C" or "CELSIUS" => (Celsius, null),
                "F" or "FAHRENHEIT" => (Fahrenheit, null),
                _ => (null, "Choose C (Celsius) or F (Fahrenheit)."),
            },
            PreferenceName.ResponseStyle => value.ToLowerInvariant() switch
            {
                "brief" or "short" => (Brief, null),
                "detailed" or "long" => (Detailed, null),
                _ => (null, "Choose brief or detailed."),
            },
            PreferenceName.DisplayName => CheckLength(value, LongestName),
            _ => CheckLength(value, LongestText),
        };
    }

    /// <summary>Checks all eight.</summary>
    /// <param name="problems">For each wrong field, what is wrong. The names are those in the JSON.</param>
    public static UserPreferences Check(UserPreferences wanted, out Dictionary<string, string[]> problems)
    {
        var found = new Dictionary<string, string[]>();
        var result = new UserPreferences(
            Read(PreferenceName.DisplayName, wanted.DisplayName), Read(PreferenceName.HomeCity, wanted.HomeCity),
            Read(PreferenceName.TemperatureUnit, wanted.TemperatureUnit), Read(PreferenceName.ResponseStyle, wanted.ResponseStyle),
            Read(PreferenceName.Languages, wanted.Languages), Read(PreferenceName.Food, wanted.Food),
            Read(PreferenceName.Travel, wanted.Travel), Read(PreferenceName.Stay, wanted.Stay));
        problems = found;
        return result;

        string? Read(PreferenceName name, string? value)
        {
            var (accepted, problem) = Check(name, value);
            if (problem is not null)
                found[System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(name.ToString())] = [problem];
            return accepted;
        }
    }

    public static UserPreferences With(this UserPreferences preferences, PreferenceName name, string? value) => name switch
    {
        PreferenceName.DisplayName => preferences with { DisplayName = value },
        PreferenceName.HomeCity => preferences with { HomeCity = value },
        PreferenceName.TemperatureUnit => preferences with { TemperatureUnit = value },
        PreferenceName.ResponseStyle => preferences with { ResponseStyle = value },
        PreferenceName.Languages => preferences with { Languages = value },
        PreferenceName.Food => preferences with { Food = value },
        PreferenceName.Travel => preferences with { Travel = value },
        PreferenceName.Stay => preferences with { Stay = value },
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "This isn't a preference."),
    };

    private static (string?, string?) CheckLength(string value, int longest) =>
        value.Length > longest ? (null, $"Use at most {longest} characters.")
        : value.Any(char.IsControl) ? (null, "Use one line of plain text.")
        : (value, null);
}
