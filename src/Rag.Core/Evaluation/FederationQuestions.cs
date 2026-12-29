using Rag.Core.Configuration;

namespace Rag.Core.Evaluation;

/// <param name="Sources">Everything that the answer must cite: "database", "web", or a folder such as "eu-policies/".</param>
public sealed record SeveralSourcesQuestion(string Question, string User, string[] Sources);

/// <param name="IsSent">True if something may be sent to the online search.</param>
/// <param name="Private">Texts that must never be in a query.</param>
public sealed record OnlineQuestion(string Question, string User, bool IsSent, string[] Private);

/// <summary>The questions in data\evaluation\federation.json.</summary>
public sealed record FederationQuestions(SeveralSourcesQuestion[] Several, OnlineQuestion[] Online)
{
    public static FederationQuestions Load(string path) => JsonFile.Read<FederationQuestions>(path);
}
