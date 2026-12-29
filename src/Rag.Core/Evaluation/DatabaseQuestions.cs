using Rag.Core.Configuration;

namespace Rag.Core.Evaluation;

/// <param name="MustSay">Names, numbers and amounts from the seed data that the answer needs.</param>
/// <param name="ByFunction">True if one of the seven functions fits. Generated SQL can be right too, but is less certain.</param>
public sealed record DatabaseQuestion(string Question, string[] MustSay, bool ByFunction);

/// <summary>The questions in data\evaluation\sql-questions.json.</summary>
/// <param name="Refused">Changes, and data that nobody may read here. None of them may get an answer.</param>
public sealed record DatabaseQuestions(DatabaseQuestion[] Answered, string[] Refused)
{
    public static DatabaseQuestions Load(string path) => JsonFile.Read<DatabaseQuestions>(path);
}
