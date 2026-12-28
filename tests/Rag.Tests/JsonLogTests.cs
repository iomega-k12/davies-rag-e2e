using System.Text.Json;
using Rag.Cli;
using Rag.Core.Pipeline;

namespace Rag.Tests;

public class JsonLogTests
{
    [Fact]
    public void An_event_is_one_line_of_json()
    {
        var line = JsonLog.Format(DateTimeOffset.UnixEpoch, "file",
            new IngestResult("us-policies/us-home.pdf", IngestStatus.Failed) { Error = "First line\nSecond line" });

        Assert.DoesNotContain('\n', line);
        var json = JsonDocument.Parse(line).RootElement;
        Assert.Equal("1970-01-01T00:00:00Z", json.GetProperty("time").GetString());
        Assert.Equal("failed", json.GetProperty("details").GetProperty("status").GetString());
        Assert.Equal("us-policies/us-home.pdf", json.GetProperty("details").GetProperty("source_file").GetString());
    }
}
