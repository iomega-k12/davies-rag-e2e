using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rag.Api.Tests;

public class HealthTests
{
    [Theory]
    [InlineData(null, HttpStatusCode.OK, "healthy")]
    [InlineData("redis", HttpStatusCode.OK, "degraded")]
    [InlineData("sqlserver", HttpStatusCode.ServiceUnavailable, "unhealthy")]
    [InlineData("qdrant", HttpStatusCode.ServiceUnavailable, "unhealthy")]
    public async Task Ready_depends_on_the_services(string? down, HttpStatusCode status, string state)
    {
        var cancel = TestContext.Current.CancellationToken;
        await using var api = new TestApi();
        api.Dependencies.Down = down;
        var client = api.CreateClient();

        var response = await client.GetAsync("/health/ready", cancel);
        var text = await response.Content.ReadAsStringAsync(cancel);

        Assert.Equal((status, state), (response.StatusCode, JsonSerializer.Deserialize<JsonElement>(text).GetProperty("status").GetString()));
        Assert.DoesNotContain("secret", text);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live", cancel)).StatusCode);
    }

    [Fact]
    public async Task Every_endpoint_is_described()
    {
        await using var api = new TestApi();
        var document = await api.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json", TestContext.Current.CancellationToken);

        var operations = document.GetProperty("paths").EnumerateObject().SelectMany(path => path.Value.EnumerateObject()).ToList();
        Assert.Equal(7, operations.Count);
        Assert.All(operations, operation => Assert.False(string.IsNullOrEmpty(operation.Value.GetProperty("summary").GetString())));
    }
}
