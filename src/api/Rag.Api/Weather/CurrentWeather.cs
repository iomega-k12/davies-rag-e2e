namespace Rag.Api.Weather;

/// <param name="Unit">C or F.</param>
/// <param name="Condition">A few words, for example "light rain".</param>
internal sealed record CurrentWeather(int Temperature, string Unit, string Condition, int Humidity);
