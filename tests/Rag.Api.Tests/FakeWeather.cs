using Rag.Api.Weather;

namespace Rag.Api.Tests;

internal sealed class FakeWeather : IWeatherService
{
    public Task<CurrentWeather> GetAsync(City city, bool fahrenheit, CancellationToken cancel = default) =>
        Task.FromResult(new CurrentWeather(fahrenheit ? 82 : 28, fahrenheit ? "F" : "C", "clear sky", 40));
}
