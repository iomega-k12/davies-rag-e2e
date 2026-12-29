using Rag.Api.Health;

namespace Rag.Api.Tests;

/// <summary>Behaves as if one service were down.</summary>
internal sealed class FakeDependencies : IDependencies
{
    public string? Down { get; set; }

    public Task PingSqlServerAsync(CancellationToken cancel) => Ping("sqlserver");
    public Task PingQdrantAsync(CancellationToken cancel) => Ping("qdrant");
    public Task PingRedisAsync(CancellationToken cancel) => Ping("redis");

    private Task Ping(string name) => name == Down ? Task.FromException(new TimeoutException("secret address")) : Task.CompletedTask;
}
