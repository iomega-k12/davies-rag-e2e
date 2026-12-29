using Microsoft.Data.SqlClient;
using Rag.Core.Configuration;

namespace Rag.Api.Data;

/// <summary>How to reach the chat database. Its login can't read the customer database, and the other login can't read this one.</summary>
internal static class AssistantDatabase
{
    public static string ConnectionString(Settings settings) => new SqlConnectionStringBuilder
    {
        DataSource = $"{settings.SqlHost},{settings.SqlPort}",
        InitialCatalog = "AssistantDb",
        UserID = "rag_app",
        Password = settings.SqlAppPassword,
        // The container signs its own certificate. A real server needs a trusted one, and then this line must go.
        TrustServerCertificate = true,
        ConnectTimeout = 5,
        ApplicationName = "Enterprise RAG API",
    }.ConnectionString;
}
