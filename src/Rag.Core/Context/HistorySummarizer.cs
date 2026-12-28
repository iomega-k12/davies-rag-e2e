using Microsoft.Extensions.AI;
using Rag.Core.Prompts;

namespace Rag.Core.Context;

/// <summary>Replaces the older messages of a long chat with a short summary.</summary>
public sealed class HistorySummarizer(IChatClient model)
{
    /// <summary>The last 3 questions and their answers stay as they are.</summary>
    public const int Kept = 6;

    /// <summary>Shortening only from here on saves a model call for most questions.</summary>
    public const int Longest = 10;

    private readonly PromptTemplate _template = PromptTemplate.Load("summarize");

    /// <returns>The same messages if the chat is still short.</returns>
    public async Task<IReadOnlyList<ChatMessage>> ShortenAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancel = default)
    {
        if (messages.Count < Longest)
            return messages;

        // An earlier summary is the first message, so it becomes part of the new one.
        var older = string.Join('\n', messages.SkipLast(Kept).Select(message => $"{message.Role}: {message.Text}"));
        var recent = messages.TakeLast(Kept);
        try
        {
            var reply = await model.GetResponseAsync(_template.Fill(new Dictionary<string, string> { ["chat"] = older }), cancellationToken: cancel);
            return reply.Text.Trim() is { Length: > 0 } summary ? [new(ChatRole.System, summary), .. recent] : [.. recent];
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            // Follow-up questions nearly always refer to the last messages.
            return [.. recent];
        }
    }
}
