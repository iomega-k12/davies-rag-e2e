using Rag.Core.Answering;

namespace Rag.Api.Chats;

/// <summary>A source as the caller sees it.</summary>
/// <param name="Kind">document, database, web or tool.</param>
/// <param name="Page">Only for a document.</param>
/// <param name="Url">Only for a website.</param>
/// <param name="Text">What the answer was written from.</param>
/// <param name="Sql">Only if a model wrote SQL for it.</param>
public sealed record SourceView(int Number, string Kind, string Title, int? Page, string Section, string? Url, string Text, string? Sql)
{
    public static SourceView From(Source source)
    {
        var chunk = source.Chunk;
        var kind = chunk.IsFromDatabase ? "database" : chunk.IsFromWeb ? "web" : chunk.IsFromTool ? "tool" : "document";
        return new SourceView(source.Number, kind, chunk.Title, kind == "document" ? chunk.Page : null, chunk.Section, chunk.Url, chunk.Text, chunk.Sql);
    }
}
