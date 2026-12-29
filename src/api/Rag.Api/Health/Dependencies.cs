using Microsoft.EntityFrameworkCore;
using Qdrant.Client;
using Rag.Api.Data;
using Rag.Core.Caching;

namespace Rag.Api.Health;

internal sealed class Dependencies(IDbContextFactory<AssistantDbContext> databases, QdrantClient qdrant, RedisSemanticCache cache) : IDependencies
{
    public async Task PingSqlServerAsync(CancellationToken cancel)
    {
        await using var database = await databases.CreateDbContextAsync(cancel);
        await database.Users.AsNoTracking().Select(user => user.UserId).FirstAsync(cancel);
    }

    public Task PingQdrantAsync(CancellationToken cancel) => qdrant.HealthAsync(cancel);

    public Task PingRedisAsync(CancellationToken cancel) => cache.CountAsync().WaitAsync(cancel);
}
