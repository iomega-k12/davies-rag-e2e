using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rag.Api.Data;
using Rag.Api.Errors;
using Rag.Api.Users;

namespace Rag.Api.Chats;

/// <summary>Saves chats and reads them again. Every method checks to whom a chat belongs.</summary>
internal sealed class ChatStore(IDbContextFactory<AssistantDbContext> databases, TimeProvider clock)
{
    private const int LongestTitle = 60;
    private const int LongestList = 100;

    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    /// <summary>Newest first.</summary>
    public async Task<IReadOnlyList<ChatSummary>> ListAsync(AssistantUser user, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var rows = await database.Chats.AsNoTracking().Where(chat => chat.UserId == user.UserId)
            .OrderByDescending(chat => chat.UpdatedAt).Take(LongestList)
            .Select(chat => new { chat.ChatId, chat.Title, chat.UpdatedAt }).ToListAsync(cancel);
        return [.. rows.Select(chat => new ChatSummary(chat.ChatId, chat.Title, Utc(chat.UpdatedAt)))];
    }

    /// <exception cref="ApiException">404: there is no such chat, or it belongs to someone else.</exception>
    public async Task<ChatView> GetAsync(AssistantUser user, Guid chatId, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var chat = await database.Chats.AsNoTracking().Include(chat => chat.Messages)
            .SingleOrDefaultAsync(chat => chat.ChatId == chatId && chat.UserId == user.UserId, cancel) ?? throw ApiException.UnknownChat;
        return new ChatView(chat.ChatId, chat.Title, Utc(chat.UpdatedAt), [.. chat.Messages.OrderBy(message => message.MessageId).Select(message => new MessageView(
            message.Role, message.Text, Utc(message.CreatedAt),
            message.DetailsJson is { } details ? JsonSerializer.Deserialize<ReplyDetails>(details, Json) : null))]);
    }

    /// <summary>Finds a chat to go on with. An unknown ID is a new chat.</summary>
    /// <exception cref="ApiException">404: it belongs to someone else.</exception>
    public async Task<SavedChat> OpenAsync(AssistantUser user, Guid chatId, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var chat = await database.Chats.AsNoTracking().SingleOrDefaultAsync(chat => chat.ChatId == chatId, cancel);
        if (chat is null)
            return new SavedChat(null, null);
        if (chat.UserId != user.UserId)
            throw ApiException.UnknownChat;
        return new SavedChat(chat.Title, chat.SessionJson is { } session ? JsonSerializer.Deserialize<JsonElement>(session) : null);
    }

    /// <summary>Saves a question with its answer, both or neither.</summary>
    /// <param name="session">Null keeps the saved one, because a stopped message isn't remembered.</param>
    public async Task<ChatSummary> SaveAsync(
        AssistantUser user, Guid chatId, string question, string answer, ReplyDetails details, JsonElement? session, CancellationToken cancel = default)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        var now = clock.GetUtcNow().UtcDateTime;
        var chat = await database.Chats.SingleOrDefaultAsync(chat => chat.ChatId == chatId, cancel);
        if (chat is null)
            database.Chats.Add(chat = new ChatRow { ChatId = chatId, UserId = user.UserId, Title = ToTitle(question), CreatedAt = now, UpdatedAt = now });
        else if (chat.UserId != user.UserId)
            throw ApiException.UnknownChat;

        chat.UpdatedAt = now;
        chat.SessionJson = session?.GetRawText() ?? chat.SessionJson;

        // One after the other, so that the IDs have the order of the chat. The transaction keeps them together.
        await using var transaction = database.Database.IsRelational() ? await database.Database.BeginTransactionAsync(cancel) : null;
        database.Messages.Add(new MessageRow { ChatId = chatId, Role = "user", Text = question, CreatedAt = now });
        await database.SaveChangesAsync(cancel);
        database.Messages.Add(new MessageRow { ChatId = chatId, Role = "assistant", Text = answer, DetailsJson = JsonSerializer.Serialize(details, Json), CreatedAt = now });
        await database.SaveChangesAsync(cancel);
        if (transaction is not null)
            await transaction.CommitAsync(cancel);
        return new ChatSummary(chatId, chat.Title, Utc(now));
    }

    private static string ToTitle(string question)
    {
        var line = string.Join(' ', question.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= LongestTitle ? line : $"{line[..(LongestTitle - 3)].TrimEnd()}...";
    }

    /// <summary>SQL Server returns times without a zone.</summary>
    private static DateTimeOffset Utc(DateTime time) => new(DateTime.SpecifyKind(time, DateTimeKind.Utc));
}
