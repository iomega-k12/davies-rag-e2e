namespace Rag.Api.Weather;

/// <summary>One of the five cities of the mockups.</summary>
internal sealed record City(string Name, double Latitude, double Longitude, string TimeZone, params string[] OtherNames)
{
    public static IReadOnlyList<City> All { get; } =
    [
        new("Pune", 18.52, 73.86, "Asia/Kolkata"),
        new("Mumbai", 19.08, 72.88, "Asia/Kolkata", "Bombay"),
        new("Bangalore", 12.97, 77.59, "Asia/Kolkata", "Bengaluru"),
        new("Hyderabad", 17.38, 78.48, "Asia/Kolkata"),
        new("New Delhi", 28.61, 77.21, "Asia/Kolkata", "Delhi"),
    ];

    public static string Names { get; } = string.Join(", ", All.Select(city => city.Name));

    /// <returns>Null if the city isn't supported.</returns>
    public static City? Find(string name) => All.FirstOrDefault(city =>
        city.OtherNames.Append(city.Name).Contains(name.Trim(), StringComparer.OrdinalIgnoreCase));
}
