namespace Rag.Core;

/// <summary>A problem the user can fix. The message is shown as it is, so it must never contain a secret.</summary>
public sealed class RagException(string message, Exception? cause = null) : Exception(message, cause);
