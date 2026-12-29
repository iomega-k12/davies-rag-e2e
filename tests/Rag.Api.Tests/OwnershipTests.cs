using System.Net;
using System.Net.Http.Json;

namespace Rag.Api.Tests;

public class OwnershipTests
{
    [Fact]
    public async Task Nobody_can_list_read_or_continue_the_chat_of_someone_else()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var api = new TestApi();
        api.Model.Answers("Covered [1].").Answers("Covered [1].");
        var (client, chat) = (api.CreateClient(), Guid.NewGuid());
        (await TestApi.SendAsync(client, TestApi.Maria, chat, "Water limit?")).EnsureSuccessStatusCode();

        Assert.Equal("[]", await client.GetStringAsync($"/api/users/{TestApi.Lukas}/chats", cancel));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(TestApi.Chat(TestApi.Lukas, chat), cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await TestApi.SendAsync(client, TestApi.Lukas, chat, "And why?")).StatusCode);
        Assert.Single(api.Model.Requests);
        Assert.Contains(chat.ToString(), await client.GetStringAsync($"/api/users/{TestApi.Maria}/chats", cancel));
    }

    [Fact]
    public async Task An_unknown_user_gets_404_everywhere()
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var api = new TestApi();
        var client = api.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync("/api/sign-in", new { userId = "nobody" }, cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/users/nobody/preferences", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/users/nobody/chats", cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await TestApi.SendAsync(client, "nobody", Guid.NewGuid(), "Water limit?")).StatusCode);
        Assert.Empty(api.Model.Requests);
    }
}
