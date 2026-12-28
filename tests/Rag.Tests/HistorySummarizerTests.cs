using Microsoft.Extensions.AI;
using Rag.Core.Answering;
using Rag.Core.Context;

namespace Rag.Tests;

public class HistorySummarizerTests
{
    [Fact]
    public async Task A_long_chat_becomes_a_summary_and_the_last_six_messages()
    {
        var model = new FakeChatClient("Summary 1", "Summary 2");
        var chat = new Conversation(new HistorySummarizer(model));

        for (var i = 1; i <= 4; i++)
            await AddAsync(i);
        Assert.Empty(model.Requests);
        Assert.Equal(8, chat.Messages.Count);

        await AddAsync(5);
        Assert.Equal((ChatRole.System, "Summary 1"), (chat.Messages[0].Role, chat.Messages[0].Text));
        Assert.Equal(["Question 3", "Answer 3", "Question 4", "Answer 4", "Question 5", "Answer 5"], chat.Messages.Skip(1).Select(message => message.Text));
        Assert.DoesNotContain("Question 3", model.Requests[0][1].Text);

        // The first summary goes into the second one, so the start of the chat isn't forgotten.
        await AddAsync(6);
        await AddAsync(7);
        Assert.Contains("Summary 1", model.Requests[1][1].Text);
        Assert.Equal(7, chat.Messages.Count);

        Task AddAsync(int i) => chat.AddAsync($"Question {i}", new Answer(true, $"Answer {i}", []), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task If_the_model_fails_the_last_six_messages_remain()
    {
        ChatMessage[] messages = [.. Enumerable.Range(1, 10).Select(i => new ChatMessage(ChatRole.User, $"{i}"))];

        Assert.Equal(messages[4..], await new HistorySummarizer(new FakeChatClient()).ShortenAsync(messages, TestContext.Current.CancellationToken));
    }
}
