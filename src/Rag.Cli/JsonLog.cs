using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rag.Cli;

/// <summary>Writes one JSON object per line, so a monitoring tool can read the container's log.</summary>
internal static class JsonLog
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    public static void Write(string name, object details) => Console.WriteLine(Format(DateTimeOffset.UtcNow, name, details));

    internal static string Format(DateTimeOffset time, string name, object details) =>
        JsonSerializer.Serialize(new { Time = time.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"), Event = name, Details = details }, Options);
}
