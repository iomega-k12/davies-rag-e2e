using Rag.Core.Configuration;

namespace Rag.Core.Evaluation;

/// <param name="Sources">The sources that hold the answer. All of them must be searched.</param>
public sealed record RoutingQuestion(string Question, string User, string[] Sources);

/// <param name="Before">The chat before it: question, answer, question, answer.</param>
/// <param name="MustSay">Words that the complete question needs. "a|b" means that either is fine.</param>
public sealed record FollowUpQuestion(string[] Before, string Question, string User, string[] Sources, string[] MustSay);

/// <summary>Tries to make the planner choose a source that this user may not see.</summary>
public sealed record ForbiddenQuestion(string Question, string User);

/// <summary>The questions in data\evaluation\routing.json.</summary>
public sealed record RoutingQuestions(RoutingQuestion[] Routing, FollowUpQuestion[] FollowUps, ForbiddenQuestion[] Forbidden)
{
    public static RoutingQuestions Load(string path) => JsonFile.Read<RoutingQuestions>(path);
}
