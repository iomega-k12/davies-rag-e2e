using Rag.Core;
using Rag.Core.Configuration;

namespace Rag.Tests;

public sealed class SettingsTests : IDisposable
{
    private const string Azure = """
        AZURE_OPENAI_ENDPOINT=https://example.com/openai/v1/
        AZURE_OPENAI_API_KEY=test-key
        AZURE_OPENAI_CHAT_DEPLOYMENT=chat
        AZURE_OPENAI_EMBEDDING_DEPLOYMENT=embedding
        """;

    private readonly string _file = Path.GetTempFileName();

    [Fact]
    public void Qdrant_and_Redis_settings_are_optional()
    {
        var settings = Load(Azure);

        Assert.Equal("127.0.0.1", settings.QdrantHost);
        Assert.Equal(6334, settings.QdrantPort);
        Assert.Equal(("127.0.0.1", 6379), (settings.RedisHost, settings.RedisPort));
    }

    [Fact]
    public void Qdrant_and_Redis_settings_can_be_changed()
    {
        var settings = Load($"{Azure}\nQDRANT_HOST=qdrant\nQDRANT_PORT=7000\nREDIS_HOST=redis\nREDIS_PORT=7001");

        Assert.Equal("qdrant", settings.QdrantHost);
        Assert.Equal(7000, settings.QdrantPort);
        Assert.Equal(("redis", 7001), (settings.RedisHost, settings.RedisPort));
    }

    [Fact]
    public void The_guard_is_only_missed_when_it_is_needed()
    {
        var settings = Load(Azure);   // enough for ingest

        Assert.Contains("AZURE_OPENAI_GUARD_DEPLOYMENT", Assert.Throws<RagException>(() => settings.GuardDeployment).Message);
        Assert.Equal("small", Load($"{Azure}\nAZURE_OPENAI_GUARD_DEPLOYMENT=small").GuardDeployment);
    }

    [Fact]
    public void The_database_password_is_only_missed_when_it_is_needed()
    {
        var settings = Load(Azure);

        Assert.Equal(("127.0.0.1", 14330), (settings.SqlHost, settings.SqlPort));
        Assert.Contains("SQL_READER_PASSWORD", Assert.Throws<RagException>(() => settings.SqlReaderPassword).Message);
        Assert.Equal("secret", Load($"{Azure}\nSQL_READER_PASSWORD=secret").SqlReaderPassword);
    }

    [Fact]
    public void An_invalid_port_is_reported_by_name_only()
    {
        var error = Assert.Throws<RagException>(() => Load($"{Azure}\nQDRANT_PORT=wrong"));

        Assert.Contains("QDRANT_PORT", error.Message);
        Assert.DoesNotContain("wrong", error.Message);
    }

    [Fact]
    public void The_schedule_is_daily_unless_it_is_set()
    {
        Assert.Equal(("0 2 * * *", "UTC"), (Load(Azure).PipelineSchedule, Load(Azure).PipelineTimeZone));
        Assert.Equal("*/5 * * * *", Load($"{Azure}\nPIPELINE_SCHEDULE=*/5 * * * *").PipelineSchedule);
    }

    public void Dispose() => File.Delete(_file);

    private Settings Load(string content)
    {
        File.WriteAllText(_file, content);
        return Settings.Load(_file);
    }
}
