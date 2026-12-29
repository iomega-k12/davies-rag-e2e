using System.Text.Json;

namespace Rag.Api.Chats;

/// <summary>What is needed to go on with a chat.</summary>
/// <param name="Session">Null for a new chat.</param>
internal sealed record SavedChat(string? Title, JsonElement? Session);
