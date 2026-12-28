namespace Rag.Core.Configuration;

/// <summary>The settings from .env. The Azure ones are required, the Qdrant ones are optional.</summary>
/// <remarks>This is a class, not a record: a record's ToString() would print the key.</remarks>
public sealed class Settings
{
    private const string EndpointName = "AZURE_OPENAI_ENDPOINT";
    private const string ApiKeyName = "AZURE_OPENAI_API_KEY";
    private const string ChatName = "AZURE_OPENAI_CHAT_DEPLOYMENT";
    private const string EmbeddingName = "AZURE_OPENAI_EMBEDDING_DEPLOYMENT";

    private const string QdrantHostName = "QDRANT_HOST";
    private const string QdrantPortName = "QDRANT_PORT";

    public Uri Endpoint { get; }
    public string ApiKey { get; }
    public string ChatDeployment { get; }
    public string EmbeddingDeployment { get; }
    public string QdrantHost { get; }
    public int QdrantPort { get; }

    private Settings(Dictionary<string, string> values)
    {
        Endpoint = Uri.TryCreate(values[EndpointName], UriKind.Absolute, out var endpoint)
            ? endpoint
            : throw new RagException($"{EndpointName} in .env isn't a valid address.");
        ApiKey = values[ApiKeyName];
        ChatDeployment = values[ChatName];
        EmbeddingDeployment = values[EmbeddingName];

        // The defaults match docker-compose.yml.
        QdrantHost = values.GetValueOrDefault(QdrantHostName) is { Length: > 0 } host ? host : "127.0.0.1";
        QdrantPort = values.GetValueOrDefault(QdrantPortName) is not { Length: > 0 } port ? 6334
            : int.TryParse(port, out var number) && number is > 0 and <= 65535 ? number
            : throw new RagException($"{QdrantPortName} in .env isn't a valid port number.");
    }

    public static Settings Load(string envFile)
    {
        if (!File.Exists(envFile))
            throw new RagException("No .env file found. Copy .env.example to .env and fill in your values.");

        var values = File.ReadLines(envFile)
            .Select(line => line.Trim())
            .Where(line => !line.StartsWith('#') && line.Contains('='))
            .Select(line => line.Split('=', 2))
            .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim().Trim('"'));

        string[] required = [EndpointName, ApiKeyName, ChatName, EmbeddingName];
        var missing = required.Where(name => values.GetValueOrDefault(name) is not { Length: > 0 } value || value.Contains('<')).ToList();

        return missing.Count == 0
            ? new Settings(values)
            : throw new RagException($"Missing in .env: {string.Join(", ", missing)}");
    }
}
