using Rag.Api.Chats;
using Rag.Api.Users;

namespace Rag.Api.Endpoints;

internal static class ChatEndpoints
{
    public static void MapChats(this IEndpointRouteBuilder api)
    {
        api.MapGet("/users/{userId}/chats", async (string userId, UserStore users, ChatStore chats, CancellationToken cancel) =>
            TypedResults.Ok(await chats.ListAsync(await users.GetAsync(userId, cancel), cancel)))
            .WithTags("Chats").WithSummary("List the user's chats, newest first")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapGet("/users/{userId}/chats/{chatId:guid}", async (string userId, Guid chatId, UserStore users, ChatStore chats, CancellationToken cancel) =>
            TypedResults.Ok(await chats.GetAsync(await users.GetAsync(userId, cancel), chatId, cancel)))
            .WithTags("Chats").WithSummary("Read a chat with its messages, sources and cards")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
