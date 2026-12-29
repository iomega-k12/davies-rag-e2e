using System.ClientModel;
using Microsoft.Extensions.AI;

namespace Rag.Core.Models;

/// <summary>Recognises that Azure itself refused a text. Azure checks every call before the model sees it.</summary>
/// <remarks>That isn't a failure. It is one more guard, and it stops some attacks that the others would have to find.</remarks>
internal static class ContentFilter
{
    public static bool Stopped(Exception error) =>
        error is ClientResultException { Status: 400 } azure
        && (azure.GetRawResponse()?.Content.ToString() ?? azure.Message).Contains("content_filter", StringComparison.OrdinalIgnoreCase);

    public static bool Stopped(ChatResponse response) => response.FinishReason == ChatFinishReason.ContentFilter;
}
