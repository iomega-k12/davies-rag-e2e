using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Rag.Api.Tests;

/// <summary>Stands in for Azure: gives the replies in order and keeps what it was asked.</summary>
internal sealed class FakeModel : IChatClient
{
    private readonly Queue<AIContent> _replies = [];

    public List<IReadOnlyList<ChatMessage>> Requests { get; } = [];
    public List<string> ToolNames { get; } = [];

    /// <summary>If set, every reply waits for it.</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>Completed as soon as the model is asked.</summary>
    public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public FakeModel Answers(string text, bool answered = true)
    {
        _replies.Enqueue(new TextContent(JsonSerializer.Serialize(new { answered, answer = text, oldEdition = "" })));
        return this;
    }

    public FakeModel Calls(string tool, params (string Name, object Value)[] arguments)
    {
        _replies.Enqueue(new FunctionCallContent($"call{_replies.Count}", tool, arguments.ToDictionary(item => item.Name, item => (object?)item.Value)));
        return this;
    }

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Requests.Add([.. messages]);
        ToolNames.AddRange(options?.Tools?.Select(tool => tool.Name) ?? []);
        Asked.TrySetResult();
        if (Gate is { } gate)
            await gate.Task.WaitAsync(cancellationToken);
        return _replies.TryDequeue(out var reply)
            ? new ChatResponse(new ChatMessage(ChatRole.Assistant, [reply]))
            : throw new InvalidOperationException("secret detail of the model");
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }
}
