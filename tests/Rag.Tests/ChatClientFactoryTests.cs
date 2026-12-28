using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using System.Text;
using Microsoft.Extensions.AI;
using Rag.Core.Configuration;
using Rag.Core.Models;
using Rag.Core.Routing;

namespace Rag.Tests;

/// <summary>Uses the real client with a fake network, so nothing leaves this computer.</summary>
public class ChatClientFactoryTests
{
    [Fact]
    public async Task A_busy_service_is_asked_again()
    {
        var network = new FakeNetwork(HttpStatusCode.TooManyRequests, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

        var response = await Client(network).GetResponseAsync("Hello", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("Hi", response.Text);
        Assert.Equal(3, network.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task A_wrong_key_or_name_is_not_tried_again(HttpStatusCode status)
    {
        var network = new FakeNetwork(status);

        var error = await Assert.ThrowsAsync<ClientResultException>(() =>
            Client(network).GetResponseAsync("Hello", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal((int)status, error.Status);
        Assert.Equal(1, network.Calls);
    }

    [Fact]
    public async Task It_gives_up_after_the_last_attempt()
    {
        var network = new FakeNetwork([.. Enumerable.Repeat(HttpStatusCode.TooManyRequests, 10)]);

        await Assert.ThrowsAsync<ClientResultException>(() =>
            Client(network).GetResponseAsync("Hello", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(1 + AzureClientOptions.MoreAttempts, network.Calls);
    }

    [Fact]
    public async Task Azure_is_told_to_enforce_the_fields()
    {
        var network = new FakeNetwork(HttpStatusCode.OK);

        await Client(network).GetResponseAsync<QueryPlanDraft>("Hello", JsonReply.Options, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Contains("\"strict\":true", network.LastRequest);
        Assert.Contains("\"additionalProperties\":false", network.LastRequest);
    }

    private static IChatClient Client(FakeNetwork network)
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, """
                AZURE_OPENAI_ENDPOINT=https://example.invalid/openai/v1/
                AZURE_OPENAI_API_KEY=test
                AZURE_OPENAI_CHAT_DEPLOYMENT=chat
                AZURE_OPENAI_EMBEDDING_DEPLOYMENT=embedding
                """);
            return ChatClientFactory.Create(Settings.Load(file), new HttpClientPipelineTransport(new HttpClient(network)));
        }
        finally
        {
            File.Delete(file);
        }
    }

    private sealed class FakeNetwork(params HttpStatusCode[] answers) : HttpMessageHandler
    {
        private const string Reply = """
            {"id":"1","object":"chat.completion","created":1,"model":"chat","choices":[{"index":0,"finish_reason":"stop","message":{"role":"assistant","content":"Hi"}}]}
            """;

        public int Calls { get; private set; }
        public string LastRequest { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = string.Concat((await request.Content!.ReadAsStringAsync(cancellationToken)).Where(letter => !char.IsWhiteSpace(letter)));
            var status = answers[Calls++];
            var response = new HttpResponseMessage(status)
            {
                Content = new StringContent(status == HttpStatusCode.OK ? Reply : "{}", Encoding.UTF8, "application/json"),
            };
            // Azure can say how long to wait. This also keeps the tests fast.
            response.Headers.Add("retry-after-ms", "1");
            return response;
        }
    }
}
