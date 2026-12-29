using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NRedisStack.RedisStackCommands;
using NRedisStack.Search;
using NRedisStack.Search.Aggregation;
using NRedisStack.Search.Literals.Enums;
using Rag.Core.Answering;
using Rag.Core.Configuration;
using StackExchange.Redis;

namespace Rag.Core.Caching;

/// <summary>Keeps the answers in Redis. Each one is a hash with a vector, and it deletes itself after a day.</summary>
public sealed class RedisSemanticCache : ISemanticCache, IAsyncDisposable
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromHours(24);

    private const string Index = "answers";
    private const string Prefix = "answer:";

    private readonly ConnectionMultiplexer _redis;
    private readonly TimeSpan _lifetime;

    private RedisSemanticCache(ConnectionMultiplexer redis, TimeSpan lifetime) => (_redis, _lifetime) = (redis, lifetime);

    private IDatabase Database => _redis.GetDatabase();

    /// <summary>Doesn't fail if Redis is down. Then every other method fails at once, and works again when Redis is back.</summary>
    public static async Task<RedisSemanticCache> ConnectAsync(Settings settings, TimeSpan? lifetime = null)
    {
        var options = new ConfigurationOptions
        {
            EndPoints = { { settings.RedisHost, settings.RedisPort } },
            AbortOnConnectFail = false,
            BacklogPolicy = BacklogPolicy.FailFast,
            // The cache should save time. Waiting long for it would do the opposite.
            ConnectTimeout = 1000,
            ConnectRetry = 1,
            AsyncTimeout = 1000,
        };
        return new RedisSemanticCache(await ConnectionMultiplexer.ConnectAsync(options), lifetime ?? DefaultLifetime);
    }

    public async Task<CachedAnswer?> FindSameAsync(CacheSlot slot, CancellationToken cancel = default)
    {
        var values = await Database.HashGetAsync(KeyOf(slot), ["question", "answer", "stored"]).WaitAsync(cancel);
        return values[1].IsNull ? null : ToAnswer(values[0], values[1], values[2], 1);
    }

    public async Task<IReadOnlyList<CachedAnswer>> FindSimilarAsync(CacheSlot slot, int count, CancellationToken cancel = default)
    {
        // Redis first keeps only the entries of this scope. The others are never compared.
        var query = new Query($"(@scope:{{{slot.Key.Scope}}})=>[KNN {count} @vector $vector AS distance]")
            .AddParam("vector", ToBytes(slot))
            .ReturnFields("question", "answer", "stored", "distance")
            .SetSortBy("distance")
            .Limit(0, count)
            .Dialect(2);
        try
        {
            var found = await Database.FT().SearchAsync(Index, query).WaitAsync(cancel);
            return [.. found.Documents.Select(entry => ToAnswer(
                entry["question"], entry["answer"], entry["stored"], 1 - double.Parse((string)entry["distance"]!, CultureInfo.InvariantCulture)))];
        }
        catch (RedisServerException ex) when (HasNoIndex(ex))
        {
            return [];
        }
    }

    public async Task StoreAsync(CacheSlot slot, Answer answer, CancellationToken cancel = default)
    {
        await CreateIndexAsync(slot.Vector!.Length).WaitAsync(cancel);

        var key = KeyOf(slot);
        var transaction = Database.CreateTransaction();
        _ = transaction.HashSetAsync(key,
        [
            new("scope", slot.Key.Scope),
            new("group", slot.Key.Group),
            new("question", slot.Question),
            new("answer", JsonSerializer.Serialize(answer)),
            new("stored", DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
            new("vector", ToBytes(slot)),
        ]);
        // Both or neither: an entry without an end would stay forever.
        _ = transaction.KeyExpireAsync(key, _lifetime);
        await transaction.ExecuteAsync().WaitAsync(cancel);
    }

    /// <summary>The number of stored answers for each access group.</summary>
    /// <exception cref="RagException">Redis can't be reached.</exception>
    public async Task<IReadOnlyDictionary<string, long>> CountAsync()
    {
        try
        {
            var request = new AggregationRequest("*").GroupBy("@group", Reducers.Count().As("count"));
            var groups = await Database.FT().AggregateAsync(Index, request);
            return Enumerable.Range(0, (int)groups.TotalResults).Select(groups.GetRow)
                .ToDictionary(row => row.GetString("group")!, row => row.GetLong("count"));
        }
        catch (RedisServerException ex) when (HasNoIndex(ex))
        {
            return new Dictionary<string, long>();
        }
        catch (Exception ex) when (ex is RedisException or RedisTimeoutException)
        {
            throw Unreachable(ex);
        }
    }

    /// <summary>Deletes all answers, and nothing else in Redis.</summary>
    /// <exception cref="RagException">Redis can't be reached.</exception>
    public async Task ClearAsync()
    {
        try
        {
            await Database.FT().DropIndexAsync(Index, dd: true);
        }
        catch (RedisServerException ex) when (HasNoIndex(ex))
        {
            // Nothing was stored yet.
        }
        catch (Exception ex) when (ex is RedisException or RedisTimeoutException)
        {
            throw Unreachable(ex);
        }
    }

    public ValueTask DisposeAsync() => _redis.DisposeAsync();

    /// <summary>Repeated before each entry, because Redis forgets the index when it restarts.</summary>
    private async Task CreateIndexAsync(int dimensions)
    {
        var fields = new Schema()
            .AddTagField("scope")
            .AddTagField("group")
            // FLAT compares with every entry of the scope. For some thousand entries that is fast, and it misses nothing.
            .AddVectorField("vector", Schema.VectorField.VectorAlgo.FLAT, new Dictionary<string, object>
            {
                ["TYPE"] = "FLOAT32",
                ["DIM"] = dimensions,
                ["DISTANCE_METRIC"] = "COSINE",
            });
        try
        {
            await Database.FT().CreateAsync(Index, new FTCreateParams().On(IndexDataType.HASH).Prefix(Prefix), fields);
        }
        catch (RedisServerException ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
        {
        }
    }

    private static bool HasNoIndex(RedisServerException error) =>
        error.Message.Contains("no such index", StringComparison.OrdinalIgnoreCase)
        || error.Message.Contains("unknown index", StringComparison.OrdinalIgnoreCase)
        || error.Message.Contains("index not found", StringComparison.OrdinalIgnoreCase);

    private static RagException Unreachable(Exception cause) =>
        new("Can't reach Redis. Start it with: docker compose up -d\nIf .env contains REDIS_HOST or REDIS_PORT, check those too.", cause);

    private static RedisKey KeyOf(CacheSlot slot) =>
        $"{Prefix}{slot.Key.Scope}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(slot.Question)))}";

    private static byte[] ToBytes(CacheSlot slot) => MemoryMarshal.AsBytes(slot.Vector.AsSpan()).ToArray();

    private static CachedAnswer ToAnswer(RedisValue question, RedisValue answer, RedisValue stored, double similarity) => new(
        question!, JsonSerializer.Deserialize<Answer>((string)answer!)!, DateTimeOffset.FromUnixTimeSeconds((long)stored), similarity);
}
