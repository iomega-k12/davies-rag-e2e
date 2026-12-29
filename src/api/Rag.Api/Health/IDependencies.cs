namespace Rag.Api.Health;

/// <summary>Asks each service whether it answers. An exception means no.</summary>
internal interface IDependencies
{
    Task PingSqlServerAsync(CancellationToken cancel);
    Task PingQdrantAsync(CancellationToken cancel);
    Task PingRedisAsync(CancellationToken cancel);
}
