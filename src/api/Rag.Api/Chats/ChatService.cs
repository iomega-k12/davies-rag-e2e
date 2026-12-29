using System.Diagnostics;
using System.Threading.Channels;
using Rag.Api.Agent;
using Rag.Api.Errors;
using Rag.Api.Users;
using Rag.Api.Weather;
using Rag.Core.Answering;
using Rag.Core.Context;
using Rag.Core.Search;

namespace Rag.Api.Chats;

/// <summary>Answers one message from start to end. Both message endpoints use it, so they can't differ.</summary>
internal sealed class ChatService(
    AnswerPipeline pipeline, AgentFactory agents, ChatSessions sessions, HistorySummarizer summarizer,
    UserStore users, ChatStore chats, ChatLocks locks, IWeatherService weather, TimeProvider clock, ILogger<ChatService> log)
{
    /// <summary>Characters in one "text" event.</summary>
    private const int PieceLength = 40;

    /// <summary>Starts to answer. Whatever is wrong with the request is thrown here, before the first event.</summary>
    /// <returns>The events, up to "done" or "error".</returns>
    /// <exception cref="ApiException">400, 404 or 409.</exception>
    public async Task<IAsyncEnumerable<ChatEvent>> SendAsync(string userId, Guid chatId, string? text, CancellationToken cancel)
    {
        var question = text?.Trim() ?? "";
        if (question.Length == 0)
            throw ApiException.EmptyMessage;

        // Whose chat it is comes before "busy". Otherwise a 409 would tell a stranger that the chat exists.
        var user = await users.GetAsync(userId, cancel);
        await chats.OpenAsync(user, chatId, cancel);
        var turn = locks.TryEnter(chatId) ?? throw ApiException.Busy;

        // From here on, the answer runs by itself and frees the chat, even if nobody reads the events.
        var events = Channel.CreateUnbounded<ChatEvent>();
        _ = Task.Run(() => RunAsync(turn, user, chatId, question, events.Writer, cancel), CancellationToken.None);
        return events.Reader.ReadAllAsync(cancel);
    }

    private async Task RunAsync(IDisposable turn, AssistantUser user, Guid chatId, string question, ChannelWriter<ChatEvent> events, CancellationToken cancel)
    {
        ChatEvent last;
        try
        {
            last = await AnswerAsync(user, chatId, question, events, cancel);
        }
        catch (Exception ex)
        {
            // Only the type: the message of an exception can contain a question or an address.
            if (!cancel.IsCancellationRequested)
                log.LogError("Message failed: {ErrorType}, caused by {CauseType}", ex.GetType().Name, ex.InnerException?.GetType().Name ?? "nothing else");
            last = new ChatEvent(ChatEvent.Error, new ErrorData(ApiException.Failed.Message));
        }

        // The chat is free before the caller hears "done", so the next message can follow at once.
        turn.Dispose();
        events.TryWrite(last);
        events.Complete();
    }

    private async Task<ChatEvent> AnswerAsync(AssistantUser user, Guid chatId, string question, ChannelWriter<ChatEvent> events, CancellationToken cancel)
    {
        var watch = Stopwatch.StartNew();
        void Send(string name, object data) => events.TryWrite(new ChatEvent(name, data));

        var steps = new StepReporter(step => Send(ChatEvent.Step, step));
        steps.Start();

        // Read again, because another message may have ended just before this one got its turn.
        var saved = await chats.OpenAsync(user, chatId, cancel);
        var history = await sessions.ReadAsync(saved.Session, cancel);
        var preferences = await users.GetPreferencesAsync(user, cancel);

        var tools = new AssistantTools(user, users, weather, clock, tool => Send(ChatEvent.Tool, tool));
        var service = new AnswerService(pipeline, new AgentAnswerWriter(agents, saved.Session, preferences, tools));
        var answer = await service.AskAsync(
            user.Access, new SearchRequest(question) { Style = ToStyle(preferences.ResponseStyle) }, history, steps,
            prepared => { if (prepared.Finished is null) steps.StartWriting(); }, cancel);

        // The answer has passed all checks. Not a single word was sent before this line.
        IReadOnlyList<SourceView> sources = [.. answer.Sources.Select(SourceView.From)];
        var cards = answer.Answered ? CardsOf(answer, tools) : [];
        foreach (var piece in Split(answer.Text))
            Send(ChatEvent.Text, new TextData(piece));
        Send(ChatEvent.Sources, sources);
        if (cards.Count > 0)
            Send(ChatEvent.Cards, cards);

        var status = answer.IsStopped ? "stopped" : answer.Answered ? "answered" : "declined";
        var details = new ReplyDetails(status, answer.FromCache, sources, cards, steps.Finished);

        // The user sees a stopped message again later, but the model never does.
        var chat = new Conversation(summarizer, history);
        if (!answer.IsStopped)
            await chat.AddAsync(question, answer, cancel);
        var summary = await chats.SaveAsync(
            user, chatId, question, answer.Text, details, answer.IsStopped ? null : await sessions.WriteAsync(chat.Messages, cancel), cancel);

        // Names and times only. Details of a step can repeat the question.
        log.LogInformation("Message {Status}, from cache: {FromCache}, {Seconds:0.0} s ({Steps})", status, answer.FromCache, watch.Elapsed.TotalSeconds,
            string.Join(", ", steps.Finished.Select(step => $"{step.Name} {step.Seconds:0.0}")));
        return new ChatEvent(ChatEvent.Done, new DoneData(summary, status, answer.FromCache));
    }

    private static AnswerStyle ToStyle(string? preference) => preference switch
    {
        PreferenceRules.Brief => AnswerStyle.Brief,
        PreferenceRules.Detailed => AnswerStyle.Detailed,
        _ => AnswerStyle.Standard,
    };

    /// <summary>Only for sources that the answer cites.</summary>
    private static IReadOnlyList<Card> CardsOf(Answer answer, AssistantTools tools) =>
    [
        .. answer.Sources.Select(source =>
            source.Chunk.Table is { Rows.Count: > 0 } table ? new RecordsCard(source.Number, table.Columns, table.Rows, table.IsCut)
            : tools.Cards.GetValueOrDefault(source.Number)).OfType<Card>(),
    ];

    /// <summary>Breaks after a space, so that no word is cut.</summary>
    internal static IEnumerable<string> Split(string text)
    {
        while (text.Length > PieceLength && text.IndexOf(' ', PieceLength) is > 0 and var end && end < text.Length - 1)
        {
            yield return text[..(end + 1)];
            text = text[(end + 1)..];
        }
        if (text.Length > 0)
            yield return text;
    }
}
