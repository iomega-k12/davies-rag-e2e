using System.Net;
using Rag.Core;
using Rag.Core.WebSearch;

namespace Rag.Tests;

public class SerperClientTests
{
    private const string Reply = """
        {"organic":[
          {"title":"Article 17","link":"https://law.example/17","snippet":"Right to erasure","date":"2 May 2026"},
          {"title":"Odd link","link":"javascript:alert(1)","snippet":"No"},
          {"title":"No preview","link":"https://law.example/18"}],
         "ads":[{"title":"Ad","link":"https://ad.example","snippet":"Buy"}]}
        """;

    [Fact]
    public async Task Only_complete_results_with_a_normal_address_are_used()
    {
        var transport = new Transport((HttpStatusCode.OK, Reply));
        using var client = new SerperClient("test-key", transport);

        var page = Assert.Single(await client.SearchAsync("erasure", TestContext.Current.CancellationToken));

        Assert.Equal(("Article 17", "law.example", "2 May 2026"), (page.Title, page.Link.Host, page.Date));
        Assert.Equal("{\"q\":\"erasure\",\"num\":5}", transport.Bodies[0]);
    }

    [Fact]
    public async Task A_busy_service_is_asked_again()
    {
        var transport = new Transport((HttpStatusCode.TooManyRequests, ""), (HttpStatusCode.InternalServerError, ""), (HttpStatusCode.OK, Reply));
        using var client = new SerperClient("test-key", transport, TimeSpan.FromMilliseconds(1));

        Assert.Single(await client.SearchAsync("erasure", TestContext.Current.CancellationToken));
        Assert.Equal(3, transport.Bodies.Count);
    }

    [Fact]
    public async Task A_wrong_key_is_not_tried_again_and_never_shown()
    {
        var transport = new Transport((HttpStatusCode.Forbidden, ""));
        using var client = new SerperClient("test-key", transport);

        var error = await Assert.ThrowsAsync<RagException>(() => client.SearchAsync("erasure", TestContext.Current.CancellationToken));

        Assert.Contains("SERPER_API_KEY", error.Message);
        Assert.DoesNotContain("test-key", error.ToString());
        Assert.Single(transport.Bodies);
    }

    private sealed class Transport(params (HttpStatusCode Status, string Body)[] replies) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancel));
            var (status, body) = replies[Bodies.Count - 1];
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }
}
