using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Rag.Api.Tests;

/// <summary>Stands in for the planning model: "weather" and "prefer" need the tools, everything else the US policies.</summary>
internal sealed class FakePlanner : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var text = messages.Last().Text;
        var question = text[(text.LastIndexOf("QUESTION", StringComparison.Ordinal) + "QUESTION".Length)..].Trim();
        List<string> sources = [];
        if (question.Contains("weather", StringComparison.OrdinalIgnoreCase) || question.Contains("prefer", StringComparison.OrdinalIgnoreCase))
            sources.Add("assistant_tools");
        if (sources.Count == 0 || question.Contains("water", StringComparison.OrdinalIgnoreCase))
            sources.Add("us_policy");
        var plan = JsonSerializer.Serialize(new { needsChat = false, question, searches = Array.Empty<string>(), sources, product = "" });
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, plan)));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
