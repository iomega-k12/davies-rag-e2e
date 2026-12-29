using Rag.Core;

namespace Rag.Api.Weather;

/// <summary>Tells the current weather. Tests replace it with a fake, so they need no internet.</summary>
internal interface IWeatherService
{
    /// <exception cref="RagException">The service can't be used at the moment.</exception>
    Task<CurrentWeather> GetAsync(City city, bool fahrenheit, CancellationToken cancel = default);
}
