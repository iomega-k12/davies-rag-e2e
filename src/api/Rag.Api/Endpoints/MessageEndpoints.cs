using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Rag.Api.Chats;

namespace Rag.Api.Endpoints;

public sealed record MessageRequest(string? Text);

/// <summary>Two ways to get the same reply: all at once, or as a stream.</summary>
internal static class MessageEndpoints
{
    public static void MapMessages(this IEndpointRouteBuilder api)
    {
        var messages = api.MapGroup("/users/{userId}/chats/{chatId:guid}/messages").WithTags("Messages")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);

        messages.MapPost("", async (string userId, Guid chatId, MessageRequest request, ChatService chats, CancellationToken cancel) =>
            TypedResults.Ok(await ReplyCollector.CollectAsync(await chats.SendAsync(userId, chatId, request.Text, cancel))))
            .WithSummary("Send a message and get the whole reply")
            .WithDescription("The caller creates the chat ID, any new GUID. A chat is saved with its first reply.")
            .ProducesProblem(StatusCodes.Status502BadGateway);

        messages.MapPost("/stream", async (string userId, Guid chatId, MessageRequest request, ChatService chats, CancellationToken cancel) =>
            TypedResults.ServerSentEvents(ToItems(await chats.SendAsync(userId, chatId, request.Text, cancel), cancel)))
            .WithSummary("Send a message and follow the reply as a stream")
            .WithDescription("Server-sent events: step, tool, text, sources, cards, then done or error. Text comes only after the answer has passed all checks.");
    }

    private static async IAsyncEnumerable<SseItem<object>> ToItems(IAsyncEnumerable<ChatEvent> events, [EnumeratorCancellation] CancellationToken cancel)
    {
        await foreach (var item in events.WithCancellation(cancel))
            yield return new SseItem<object>(item.Data, item.Name);
    }
}
