using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rag.Api.Data;
using Rag.Api.Health;
using Rag.Api.Weather;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using Rag.Core.Guardrails;
using Rag.Core.Routing;

namespace Rag.Api.Tests;

/// <summary>The real API over HTTP. Only Azure, the databases and the weather service are replaced.</summary>
/// <param name="data">Share it between two of them to test a restart.</param>
internal sealed class TestApi(InMemoryDatabaseRoot? data = null) : WebApplicationFactory<Program>
{
    public const string Maria = "maria.lopez";
    public const string Lukas = "lukas.weber";

    private static readonly FolderRules Rules = new(new Dictionary<string, FolderRule>
    {
        ["us"] = new("us", "us_policy", "US", ["business_user"], "US policies", []),
        ["eu"] = new("eu", "eu_policy", "EU", ["business_user"], "EU policies", []),
    });

    private readonly InMemoryDatabaseRoot _data = data ?? new();

    /// <summary>Set it before the first request. The rules of the guard then run too.</summary>
    public bool HasGuard { get; init; }

    public FakeModel Model { get; } = new();
    public FakeDependencies Dependencies { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.ConfigureTestServices(services =>
    {
        services.RemoveAll<IDbContextOptionsConfiguration<AssistantDbContext>>();
        services.RemoveAll<DbContextOptions<AssistantDbContext>>();
        services.RemoveAll<IDbContextFactory<AssistantDbContext>>();
        services.AddDbContextFactory<AssistantDbContext>(options => options.UseInMemoryDatabase("assistant", _data));
        services.AddSingleton<IChatClient>(Model);
        services.AddSingleton<IWeatherService, FakeWeather>();
        services.AddSingleton<IDependencies>(Dependencies);
        services.AddSingleton(new AnswerPipeline(new FakeSearch(), new QueryPlanner(new FakePlanner(), Rules, hasTools: true),
            inputGuard: HasGuard ? new InputGuard(new FakePlanner(), hasTools: true) : null));
    });

    protected override void ConfigureClient(HttpClient client)
    {
        using var database = Open();
        if (!database.Users.Any())
        {
            database.Users.AddRange(
                new UserRow { UserId = Maria, DisplayName = "Maria Lopez", Role = "business_user", Region = "US" },
                new UserRow { UserId = Lukas, DisplayName = "Lukas Weber", Role = "business_user", Region = "EU" });
            database.SaveChanges();
        }
        base.ConfigureClient(client);
    }

    public AssistantDbContext Open() => Services.GetRequiredService<IDbContextFactory<AssistantDbContext>>().CreateDbContext();

    public static string Chat(string user, Guid chat) => $"/api/users/{user}/chats/{chat}";

    public static Task<HttpResponseMessage> SendAsync(HttpClient client, string user, Guid chat, string? text, CancellationToken? cancel = null) =>
        client.PostAsJsonAsync($"{Chat(user, chat)}/messages", new { text }, cancel ?? TestContext.Current.CancellationToken);

    public static async Task<List<(string Name, JsonElement Data)>> StreamAsync(HttpClient client, string user, Guid chat, string text)
    {
        var cancel = TestContext.Current.CancellationToken;
        using var response = await client.PostAsJsonAsync($"{Chat(user, chat)}/messages/stream", new { text }, cancel);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        var events = new List<(string, JsonElement)>();
        await foreach (var item in SseParser.Create(await response.Content.ReadAsStreamAsync(cancel)).EnumerateAsync(cancel))
            events.Add((item.EventType, JsonSerializer.Deserialize<JsonElement>(item.Data)));
        return events;
    }
}
