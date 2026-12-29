using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rag.Api.Tests;

public class ToolTests
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_weather_uses_the_saved_unit_and_comes_with_a_card()
    {
        await using var api = new TestApi();
        var (client, chat) = (api.CreateClient(), Guid.NewGuid());
        api.Model.Calls("save_preference", ("name", "TemperatureUnit"), ("value", "fahrenheit")).Answers("Saved: Fahrenheit [1].")
            .Calls("get_weather", ("city", "Pune")).Answers("It is 82 °F in Pune [1].");

        await TestApi.StreamAsync(client, TestApi.Maria, chat, "I prefer Fahrenheit");
        var events = await TestApi.StreamAsync(client, TestApi.Maria, chat, "Weather in Pune?");

        var card = events.Single(item => item.Name == "cards").Data[0];
        Assert.Equal(("weather", 82, "F"), (card.GetProperty("kind").GetString(), card.GetProperty("temperature").GetInt32(), card.GetProperty("unit").GetString()));
        Assert.Equal(["running", "done"], events.Where(item => item.Name == "tool").Select(item => item.Data.GetProperty("status").GetString()));
        Assert.Equal("tool", events.Single(item => item.Name == "sources").Data[0].GetProperty("kind").GetString());
        var preferences = await client.GetFromJsonAsync<JsonElement>($"/api/users/{TestApi.Maria}/preferences", Cancel);
        Assert.Equal("F", preferences.GetProperty("temperatureUnit").GetString());
        Assert.False(preferences.TryGetProperty("usesFahrenheit", out _));
    }

    [Fact]
    public async Task An_unsupported_city_lists_the_five_even_if_the_model_gives_up()
    {
        await using var api = new TestApi();
        api.Model.Calls("get_weather", ("city", "Chennai")).Answers("", answered: false);

        var reply = await (await TestApi.SendAsync(api.CreateClient(), TestApi.Maria, Guid.NewGuid(), "Weather in Chennai?")).Content.ReadFromJsonAsync<JsonElement>(Cancel);

        Assert.Contains("Pune, Mumbai, Bangalore, Hyderabad, New Delhi", reply.GetProperty("text").GetString());
        Assert.Equal("answered", reply.GetProperty("details").GetProperty("status").GetString());
    }

    [Fact]
    public async Task An_invalid_preference_is_not_saved()
    {
        await using var api = new TestApi();
        var client = api.CreateClient();
        api.Model.Calls("save_preference", ("name", "HomeCity"), ("value", "Paris")).Answers("Paris isn't possible [1].");

        (await TestApi.SendAsync(client, TestApi.Maria, Guid.NewGuid(), "I prefer Paris as my city")).EnsureSuccessStatusCode();
        var response = await client.PutAsJsonAsync($"/api/users/{TestApi.Maria}/preferences", new { homeCity = "Paris", temperatureUnit = "K", food = "vegetarian" }, Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Cancel);
        Assert.Equal(["homeCity", "temperatureUnit"], problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Order());
        await using var database = api.Open();
        Assert.Empty(database.Preferences);
    }

    [Fact]
    public async Task A_question_about_a_policy_gets_no_tools()
    {
        await using var api = new TestApi();
        api.Model.Answers("Covered [1].");

        await TestApi.SendAsync(api.CreateClient(), TestApi.Maria, Guid.NewGuid(), "Is water covered?");

        Assert.Empty(api.Model.ToolNames);
    }

    [Fact]
    public async Task One_answer_can_use_a_document_and_a_tool_and_a_second_draft_calls_the_tool_only_once()
    {
        await using var api = new TestApi();
        api.Model.Calls("get_weather", ("city", "Pune")).Answers("No source.")
            .Calls("get_weather", ("city", "Pune")).Answers("Water damage is covered up to $20,000 [1]. It is 28 °C in Pune [2].");

        var events = await TestApi.StreamAsync(api.CreateClient(), TestApi.Maria, Guid.NewGuid(), "What is the water limit, and the weather in Pune?");

        Assert.Equal(["document", "tool"], events.Single(item => item.Name == "sources").Data.EnumerateArray().Select(source => source.GetProperty("kind").GetString()));
        Assert.Equal(2, events.Count(item => item.Name == "tool"));   // one start and one end
    }

    [Fact]
    public async Task Null_clears_a_preference()
    {
        await using var api = new TestApi();
        var client = api.CreateClient();
        var address = $"/api/users/{TestApi.Maria}/preferences";

        await client.PutAsJsonAsync(address, new { homeCity = "bengaluru", responseStyle = "Brief" }, Cancel);
        Assert.Equal("Bangalore", (await client.GetFromJsonAsync<JsonElement>(address, Cancel)).GetProperty("homeCity").GetString());
        await client.PutAsJsonAsync(address, new { homeCity = (string?)null, responseStyle = "brief" }, Cancel);

        var saved = await client.GetFromJsonAsync<JsonElement>(address, Cancel);
        Assert.Equal((JsonValueKind.Null, "brief"), (saved.GetProperty("homeCity").ValueKind, saved.GetProperty("responseStyle").GetString()));
    }
}
