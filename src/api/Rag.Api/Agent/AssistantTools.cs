using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.AI;
using Rag.Api.Chats;
using Rag.Api.Users;
using Rag.Api.Weather;
using Rag.Core;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Api.Agent;

/// <summary>What the agent can do for one user during one message. Every result becomes a numbered source, so it's cited and checked like a document.</summary>
/// <param name="user">From the request. The model can't choose for whom a tool works.</param>
/// <param name="report">Gets an event when a tool starts and when it's done.</param>
internal sealed class AssistantTools(AssistantUser user, UserStore users, IWeatherService weather, TimeProvider clock, Action<ToolView> report)
{
    /// <summary>Far more than a question needs. It only stops a model that calls in circles.</summary>
    private const int MostCalls = 10;

    private readonly Dictionary<string, string> _done = [];
    private readonly List<Source> _sources = [];
    private readonly Dictionary<int, Card> _cards = [];
    private readonly SemaphoreSlim _oneAtATime = new(1);
    private int _first;

    public IReadOnlyList<Source> Sources => _sources;

    /// <summary>What the UI shows for a source, by its number.</summary>
    public IReadOnlyDictionary<int, Card> Cards => _cards;

    /// <param name="prepared">How many sources there are already. The numbers go on from there.</param>
    public IReadOnlyList<AITool> Start(int prepared)
    {
        _first = prepared + 1;
        return
        [
            AIFunctionFactory.Create(GetWeatherAsync, "get_weather", "The current weather in a city."),
            AIFunctionFactory.Create(GetLocalTimeAsync, "get_local_time", "The date and time now in a city."),
            AIFunctionFactory.Create(ShowPreferencesAsync, "show_preferences", "All saved preferences of the user."),
            AIFunctionFactory.Create(SavePreferenceAsync, "save_preference", "Saves one preference, because the user asked for it."),
        ];
    }

    private Task<string> GetWeatherAsync(
        [Description("The name of the city, or an empty text for the user's home city")] string city, CancellationToken cancel) =>
        CallAsync("get_weather", city, async () =>
        {
            var preferences = await users.GetPreferencesAsync(user, cancel);
            if (FindCity(city, preferences) is not { } found)
                return UnknownCity(city);

            var now = await weather.GetAsync(found, preferences.UsesFahrenheit, cancel);
            var time = LocalTime(found);
            return new ToolResult("Weather from Open-Meteo", found.Name,
                $"Weather in {found.Name} now: {now.Temperature} °{now.Unit}, {now.Condition}, humidity {now.Humidity}%. Local time: {Describe(time)}.",
                new WeatherCard(found.Name, now.Temperature, now.Unit, now.Condition, now.Humidity, time));
        }, cancel);

    private Task<string> GetLocalTimeAsync(
        [Description("The name of the city, or an empty text for the user's home city")] string city, CancellationToken cancel) =>
        CallAsync("get_local_time", city, async () =>
        {
            if (FindCity(city, await users.GetPreferencesAsync(user, cancel)) is not { } found)
                return UnknownCity(city);

            var time = LocalTime(found);
            return new ToolResult("Local time", found.Name, $"Local time in {found.Name} now: {Describe(time)}.", new TimeCard(found.Name, time));
        }, cancel);

    private Task<string> ShowPreferencesAsync(CancellationToken cancel) => CallAsync("show_preferences", "", async () =>
    {
        var saved = await users.GetPreferencesAsync(user, cancel);
        (string Name, string? Value)[] all =
        [
            ("display name", saved.DisplayName), ("home city", saved.HomeCity), ("temperature unit", Unit(saved.TemperatureUnit)), ("response style", saved.ResponseStyle),
            ("languages", saved.Languages), ("food", saved.Food), ("travel", saved.Travel), ("stay", saved.Stay),
        ];
        return new ToolResult("Your preferences", "Saved values",
            "Your saved preferences:\n" + string.Join('\n', all.Select(item => $"- {item.Name}: {item.Value ?? "(not set)"}")), null);
    }, cancel);

    private Task<string> SavePreferenceAsync(
        [Description("Which preference")] PreferenceName name,
        [Description("The new value. TemperatureUnit: C or F. ResponseStyle: brief or detailed. An empty text clears it")] string value, CancellationToken cancel) =>
        CallAsync("save_preference", $"{name}={value}", async () =>
        {
            var (accepted, problem) = PreferenceRules.Check(name, value);
            if (problem is not null)
                return new ToolResult("Your preferences", "Not saved", $"Your preference wasn't saved. {problem}", null);

            await users.SavePreferencesAsync(user, (await users.GetPreferencesAsync(user, cancel)).With(name, accepted), cancel);
            var label = Words(name);
            var text = accepted is null ? $"Your preference \"{label}\" was cleared." : $"Saved. Your {label} is now: {(name == PreferenceName.TemperatureUnit ? Unit(accepted) : accepted)}.";
            // Otherwise someone who saves "Hindi" would think that it doesn't work.
            if (name == PreferenceName.Languages && accepted is not null)
                text += " It is only stored: answers stay in English.";
            return new ToolResult("Your preferences", "Saved", text, new PreferenceCard(name, accepted));
        }, cancel);

    /// <summary>Runs a tool once. The second draft asks for the same again and gets the same source, so nothing is done twice.</summary>
    private async Task<string> CallAsync(string name, string input, Func<Task<ToolResult>> run, CancellationToken cancel)
    {
        await _oneAtATime.WaitAsync(cancel);
        try
        {
            var key = $"{name} {input.Trim()}";
            if (_done.TryGetValue(key, out var known))
                return known;
            if (_done.Count == MostCalls)
                return "No more tools can be used for this question. Answer with what you have.";

            var callId = $"{_done.Count + 1}";
            report(new ToolView(callId, name, ToolView.Running, null));
            ToolResult result;
            try
            {
                result = await run();
            }
            catch (Exception ex) when (!cancel.IsCancellationRequested)
            {
                result = new ToolResult(name, "Not available", ex is RagException ? ex.Message : "This can't be used at the moment.", null) { Failed = true };
            }
            report(new ToolView(callId, name, result.Failed ? ToolView.Failed : ToolView.Done, result.Card));

            var number = _first + _sources.Count;
            _sources.Add(new Source(number, new SearchResult(1, result.Title, 0, result.Section, result.Text, SearchResult.ToolStrategy, "", "Global")));
            if (result.Card is { } card)
                _cards[number] = card;
            return _done[key] = $"Source [{number}]: {result.Text}";
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    private static City? FindCity(string city, UserPreferences preferences) =>
        City.Find(string.IsNullOrWhiteSpace(city) ? preferences.HomeCity ?? "" : city);

    private static ToolResult UnknownCity(string city) => new("Supported cities", "Weather and time",
        $"{(string.IsNullOrWhiteSpace(city) ? "You named no city, and no home city is saved." : "That city isn't supported.")} Weather and local time are only available for: {City.Names}.", null);

    private DateTimeOffset LocalTime(City city) => TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(city.TimeZone));

    /// <summary>In both forms, so the check finds the figures whichever one the answer uses.</summary>
    private static string Describe(DateTimeOffset time) => time.ToString("dddd, MMMM d, yyyy, h:mm tt '('HH:mm')'", CultureInfo.InvariantCulture);

    private static string? Unit(string? unit) => unit switch
    {
        PreferenceRules.Fahrenheit => "Fahrenheit (°F)",
        PreferenceRules.Celsius => "Celsius (°C)",
        _ => unit,
    };

    private static string Words(PreferenceName name) => name switch
    {
        PreferenceName.DisplayName => "display name",
        PreferenceName.HomeCity => "home city",
        PreferenceName.TemperatureUnit => "temperature unit",
        PreferenceName.ResponseStyle => "response style",
        _ => name.ToString().ToLowerInvariant(),
    };
}
