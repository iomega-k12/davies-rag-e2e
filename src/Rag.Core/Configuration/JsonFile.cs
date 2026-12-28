using System.Text.Encodings.Web;
using System.Text.Json;

namespace Rag.Core.Configuration;

/// <summary>Reads and writes JSON files with snake_case names, the same style as the chunk metadata.</summary>
public static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static T Read<T>(string path)
    {
        if (!File.Exists(path))
            throw new RagException($"File not found: {path}");

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
                ?? throw new RagException($"The file is empty: {path}");
        }
        catch (JsonException ex)
        {
            throw new RagException($"{path} isn't valid: {ex.Message}");
        }
    }

    public static void Write<T>(string path, T value) =>
        File.WriteAllText(path, JsonSerializer.Serialize(value, Options) + Environment.NewLine);
}
