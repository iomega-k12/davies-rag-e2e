using Rag.Core.Answering;

namespace Rag.Core.Caching;

/// <param name="Question">Someone else in the same access group may have asked it. Never show it to the user.</param>
/// <param name="Similarity">How close the new question is, from 0 to 1.</param>
public sealed record CachedAnswer(string Question, Answer Answer, DateTimeOffset StoredAt, double Similarity);
