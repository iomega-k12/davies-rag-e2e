namespace Rag.Core.StructuredData;

/// <summary>The query was wrong, not the database. The model gets the message and may correct its query once.</summary>
public sealed class DatabaseQueryException(string message, Exception? cause = null) : Exception(message, cause);
