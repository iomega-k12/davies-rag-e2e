using System.ClientModel;
using Grpc.Core;
using Rag.Core;

namespace Rag.Cli;

/// <summary>Turns an error into a message that says what to do. It never contains a key or an address.</summary>
internal static class ErrorMessages
{
    /// <returns>Null for an error we didn't expect.</returns>
    public static string? For(Exception error) => error switch
    {
        // A guard stops the question if its model fails. A wrong key or name in .env needs its own message.
        RagException { InnerException: ClientResultException { Status: 401 or 403 or 404 } azure } => For(azure),
        RagException => error.Message,
        RpcException { StatusCode: StatusCode.Unavailable or StatusCode.DeadlineExceeded } =>
            "Can't reach Qdrant. Start it with: docker compose up -d\nIf .env contains QDRANT_HOST or QDRANT_PORT, check those too.",
        // Only the status is used, because Azure's own message may contain the endpoint.
        ClientResultException azure => azure.Status switch
        {
            401 or 403 => "Azure rejected the key. Check AZURE_OPENAI_API_KEY and AZURE_OPENAI_ENDPOINT in .env.",
            404 => "Azure can't find the deployment. Check the endpoint and the deployment names in .env.",
            429 => "Azure is receiving too many requests. Wait a minute and try again.",
            _ => $"Azure returned an error ({azure.Status}).",
        },
        HttpRequestException or AggregateException or TaskCanceledException =>
            "Can't reach Azure. Check your connection and AZURE_OPENAI_ENDPOINT in .env.",
        _ => null,
    };
}
