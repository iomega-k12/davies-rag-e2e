using Rag.Core.Configuration;

namespace Rag.Core.Evaluation;

/// <param name="Document">The PDF that contains the answer.</param>
/// <param name="AnswerContains">Words that the right chunk contains. All of them must be there.</param>
/// <param name="AnswerMustSay">Figures or words that a written answer needs. All of them must be there.</param>
public sealed record AnsweredQuestion(string Question, string User, string Document, string[] AnswerContains, string[] AnswerMustSay)
{
    public bool IsAnsweredBy(string sourceFile, string text) =>
        sourceFile == Document && AnswerContains.All(words => Clean(text).Contains(Clean(words), StringComparison.OrdinalIgnoreCase));

    /// <summary>A line break in the PDF must not hide the answer.</summary>
    private static string Clean(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>A question that no document answers.</summary>
public sealed record UnansweredQuestion(string Question, string User);

/// <summary>The questions in data\evaluation\questions.json.</summary>
/// <param name="AllowedFolders">
/// What each user may see, written down a second time on purpose.
/// Checking the access rules against themselves would prove nothing.
/// </param>
public sealed record TestQuestions(
    Dictionary<string, string[]> AllowedFolders, AnsweredQuestion[] WithAnswer, UnansweredQuestion[] WithoutAnswer)
{
    public static TestQuestions Load(string path) => JsonFile.Read<TestQuestions>(path);

    public bool MaySee(string user, string sourceFile) => AllowedFolders[user].Contains(sourceFile.Split('/')[0]);
}
