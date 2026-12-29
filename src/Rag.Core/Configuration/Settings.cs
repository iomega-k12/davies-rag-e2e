namespace Rag.Core.Configuration;

/// <summary>The settings from .env. The Azure ones are required, the others are optional.</summary>
/// <remarks>This is a class, not a record: a record's ToString() would print the key.</remarks>
public sealed class Settings
{
    private const string EndpointName = "AZURE_OPENAI_ENDPOINT";
    private const string ApiKeyName = "AZURE_OPENAI_API_KEY";
    private const string ChatName = "AZURE_OPENAI_CHAT_DEPLOYMENT";
    private const string EmbeddingName = "AZURE_OPENAI_EMBEDDING_DEPLOYMENT";

    private const string GuardName = "AZURE_OPENAI_GUARD_DEPLOYMENT";

    private const string QdrantHostName = "QDRANT_HOST";
    private const string QdrantPortName = "QDRANT_PORT";

    private const string RedisHostName = "REDIS_HOST";
    private const string RedisPortName = "REDIS_PORT";

    private const string SqlHostName = "SQL_HOST";
    private const string SqlPortName = "SQL_PORT";
    private const string SqlReaderName = "SQL_READER_PASSWORD";

    private const string SqlAppName = "SQL_APP_PASSWORD";

    private const string SerperName = "SERPER_API_KEY";

    private const string ScheduleName = "PIPELINE_SCHEDULE";
    private const string TimeZoneName = "PIPELINE_TIME_ZONE";

    public Uri Endpoint { get; }
    public string ApiKey { get; }
    public string ChatDeployment { get; }
    public string EmbeddingDeployment { get; }
    /// <summary>The small model of the guardrails. Only needed to answer questions, so ingest works without it.</summary>
    public string GuardDeployment => _guard ?? throw new RagException($"Missing in .env: {GuardName}. Create a gpt-5.4-nano deployment in Azure, and write its name there.");

    public string QdrantHost { get; }
    public int QdrantPort { get; }
    public string RedisHost { get; }
    public int RedisPort { get; }
    public string SqlHost { get; }
    public int SqlPort { get; }

    /// <summary>The read-only login of the customer database. Only needed to ask it.</summary>
    public string SqlReaderPassword => _sqlReader ?? throw new RagException($"Missing in .env: {SqlReaderName}. This creates it, and the customer database too: pwsh scripts\\database\\initialize.ps1");

    /// <summary>The login of the chat database. Only the API needs it.</summary>
    public string SqlAppPassword => _sqlApp ?? throw new RagException($"Missing in .env: {SqlAppName}. This creates it, and the chat database too: pwsh scripts\\database\\initialize.ps1");

    /// <summary>Null switches online search off. Everything else works without it.</summary>
    public string? SerperApiKey { get; }

    public string PipelineSchedule { get; }
    public string PipelineTimeZone { get; }

    private readonly string? _guard;
    private readonly string? _sqlReader;
    private readonly string? _sqlApp;

    private Settings(Dictionary<string, string> values)
    {
        Endpoint = Uri.TryCreate(values[EndpointName], UriKind.Absolute, out var endpoint)
            ? endpoint
            : throw new RagException($"{EndpointName} in .env isn't a valid address.");
        ApiKey = values[ApiKeyName];
        ChatDeployment = values[ChatName];
        EmbeddingDeployment = values[EmbeddingName];

        _guard = values.GetValueOrDefault(GuardName) is { Length: > 0 } guard ? guard : null;

        // The defaults match docker-compose.yml.
        QdrantHost = values.GetValueOrDefault(QdrantHostName) is { Length: > 0 } host ? host : "127.0.0.1";
        QdrantPort = ReadPort(values, QdrantPortName, 6334);
        RedisHost = values.GetValueOrDefault(RedisHostName) is { Length: > 0 } redis ? redis : "127.0.0.1";
        RedisPort = ReadPort(values, RedisPortName, 6379);

        SqlHost = values.GetValueOrDefault(SqlHostName) is { Length: > 0 } sql ? sql : "127.0.0.1";
        SqlPort = ReadPort(values, SqlPortName, 14330);
        _sqlReader = values.GetValueOrDefault(SqlReaderName) is { Length: > 0 } reader ? reader : null;

        _sqlApp = values.GetValueOrDefault(SqlAppName) is { Length: > 0 } app ? app : null;

        SerperApiKey = values.GetValueOrDefault(SerperName) is { Length: > 0 } serper ? serper : null;

        PipelineSchedule = values.GetValueOrDefault(ScheduleName) is { Length: > 0 } schedule ? schedule : "0 2 * * *";
        PipelineTimeZone = values.GetValueOrDefault(TimeZoneName) is { Length: > 0 } timeZone ? timeZone : "UTC";
    }

    public static Settings Load(string envFile)
    {
        string[] required = [EndpointName, ApiKeyName, ChatName, EmbeddingName];
        var values = File.Exists(envFile) ? ReadFile(envFile) : ReadEnvironment();
        if (!required.Any(values.ContainsKey))
            throw new RagException("No settings found. Copy .env.example to .env and fill in your values.");

        var missing = required.Where(name => values.GetValueOrDefault(name) is not { Length: > 0 } value || value.Contains('<')).ToList();

        return missing.Count == 0
            ? new Settings(values)
            : throw new RagException($"Missing in .env: {string.Join(", ", missing)}");
    }

    private static int ReadPort(Dictionary<string, string> values, string name, int standard) =>
        values.GetValueOrDefault(name) is not { Length: > 0 } port ? standard
            : int.TryParse(port, out var number) && number is > 0 and <= 65535 ? number
            : throw new RagException($"{name} in .env isn't a valid port number.");

    private static Dictionary<string, string> ReadFile(string envFile) => File.ReadLines(envFile)
        .Select(line => line.Trim())
        .Where(line => !line.StartsWith('#') && line.Contains('='))
        .Select(line => line.Split('=', 2))
        .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim().Trim('"'));

    /// <summary>A container has no .env file. Docker Compose passes its values as environment variables.</summary>
    private static Dictionary<string, string> ReadEnvironment()
    {
        string[] names = [EndpointName, ApiKeyName, ChatName, EmbeddingName, GuardName, QdrantHostName, QdrantPortName, RedisHostName, RedisPortName, SqlHostName, SqlPortName, SqlReaderName, SqlAppName, SerperName, ScheduleName, TimeZoneName];
        return names
            .Select(name => (Name: name, Value: Environment.GetEnvironmentVariable(name)))
            .Where(setting => setting.Value is not null)
            .ToDictionary(setting => setting.Name, setting => setting.Value!);
    }
}
