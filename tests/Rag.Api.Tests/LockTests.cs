using System.Net;

namespace Rag.Api.Tests;

public class LockTests
{
    [Fact]
    public async Task A_second_message_waits_for_nobody_and_gets_409()
    {
        await using var api = new TestApi();
        api.Model.Gate = new TaskCompletionSource();
        api.Model.Answers("Covered [1].").Answers("Covered [1].");
        var (client, chat) = (api.CreateClient(), Guid.NewGuid());

        var first = TestApi.SendAsync(client, TestApi.Maria, chat, "Water limit?");
        await api.Model.Asked.Task;
        Assert.Equal(HttpStatusCode.Conflict, (await TestApi.SendAsync(client, TestApi.Maria, chat, "And why?")).StatusCode);

        api.Model.Gate.SetResult();
        Assert.Equal(HttpStatusCode.OK, (await first).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TestApi.SendAsync(client, TestApi.Maria, chat, "And why?")).StatusCode);
    }

    [Fact]
    public async Task A_cancelled_message_frees_the_chat_and_is_not_saved()
    {
        await using var api = new TestApi();
        api.Model.Gate = new TaskCompletionSource();
        api.Model.Answers("Covered [1].");
        var (client, chat) = (api.CreateClient(), Guid.NewGuid());

        using var stop = new CancellationTokenSource();
        var first = TestApi.SendAsync(client, TestApi.Maria, chat, "Cancelled question", stop.Token);
        await api.Model.Asked.Task;
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);

        api.Model.Gate.SetResult();
        await WaitUntilFreeAsync();
        await using var database = api.Open();
        Assert.Equal(["Water limit?"], database.Messages.Where(message => message.Role == "user").Select(message => message.Text));

        // The server notices a cancelled request a moment later.
        async Task WaitUntilFreeAsync()
        {
            for (var i = 0; i < 100; i++)
            {
                var status = (await TestApi.SendAsync(client, TestApi.Maria, chat, "Water limit?")).StatusCode;
                if (status == HttpStatusCode.OK)
                    return;
                Assert.Equal(HttpStatusCode.Conflict, status);
                await Task.Delay(50, TestContext.Current.CancellationToken);
            }
            Assert.Fail("The chat stayed busy.");
        }
    }

    [Fact]
    public async Task An_error_frees_the_chat()
    {
        await using var api = new TestApi();
        var (client, chat) = (api.CreateClient(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadGateway, (await TestApi.SendAsync(client, TestApi.Maria, chat, "Water limit?")).StatusCode);
        api.Model.Answers("Covered [1].");
        Assert.Equal(HttpStatusCode.OK, (await TestApi.SendAsync(client, TestApi.Maria, chat, "Water limit?")).StatusCode);
    }
}
