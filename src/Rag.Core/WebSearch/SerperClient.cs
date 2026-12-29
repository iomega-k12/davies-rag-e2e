using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Rag.Core.WebSearch;

/// <summary>Searches with Serper, a paid service that returns Google's results as JSON.</summary>
/// <remarks>A class, not a record: a record's ToString() would print the key.</remarks>
public sealed class SerperClient : IWebSearch, IDisposable
{
    public const int Results = 5;

    private const int MoreAttempts = 2;

    /// <summary>For each attempt.</summary>
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(8);

    private static readonly Uri Address = new("https://google.serper.dev/search");

    private readonly HttpClient _http;
    private readonly string _key;

    /// <param name="transport">Only for tests: answers instead of Serper.</param>
    /// <param name="wait">Before the second attempt. Later ones wait longer.</param>
    public SerperClient(string key, HttpMessageHandler? transport = null, TimeSpan? wait = null)
    {
        _key = key;

        // Tries again if Serper is too busy (429), has a problem (5xx) or doesn't answer. A wrong key isn't tried again.
        var pipeline = new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = MoreAttempts,
                Delay = wait ?? TimeSpan.FromMilliseconds(500),
                BackoffType = DelayBackoffType.Exponential,
            })
            .AddTimeout(TimeLimit)
            .Build();
        _http = new HttpClient(new ResilienceHandler(pipeline) { InnerHandler = transport ?? new HttpClientHandler() });
    }

    public async Task<IReadOnlyList<WebResult>> SearchAsync(string query, CancellationToken cancel = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, Address) { Content = JsonContent.Create(new { q = query, num = Results }) };
            request.Headers.Add("X-API-KEY", _key);
            using var response = await _http.SendAsync(request, cancel);
            if (!response.IsSuccessStatusCode)
                throw new RagException(Explain(response.StatusCode));

            using var reply = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancel), cancellationToken: cancel);
            return Read(reply.RootElement);
        }
        catch (Exception ex) when (ex is not RagException && !cancel.IsCancellationRequested)
        {
            throw new RagException("The online search can't be reached.", ex);
        }
    }

    /// <summary>Only the normal results. Ads and Google's own summaries have no clear source.</summary>
    private static IReadOnlyList<WebResult> Read(JsonElement reply)
    {
        if (!reply.TryGetProperty("organic", out var items) || items.ValueKind != JsonValueKind.Array)
            return [];

        var results = new List<WebResult>();
        foreach (var item in items.EnumerateArray())
        {
            if (Text(item, "title") is { Length: > 0 } title && Text(item, "snippet") is { Length: > 0 } snippet
                && Uri.TryCreate(Text(item, "link"), UriKind.Absolute, out var link) && link.Scheme is "https" or "http")
                results.Add(new WebResult(title, link, snippet, Text(item, "date")));
        }
        return [.. results.Take(Results)];
    }

    private static string? Text(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string Explain(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "Serper rejected the key. Check SERPER_API_KEY in .env.",
        HttpStatusCode.BadRequest => "Serper refused the search. The free amount may be used up.",
        HttpStatusCode.TooManyRequests => "Serper is receiving too many requests.",
        _ => $"Serper returned an error ({(int)status}).",
    };

    public void Dispose() => _http.Dispose();
}
