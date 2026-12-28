using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;

namespace Rag.Core.Evaluation;

/// <summary>Asks every test question and compares the answers with the known ones, in code and without a model.</summary>
public sealed partial class AnswerEvaluator(AnswerService service, TestQuestions questions, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    public const int ParallelQuestions = 4;

    public async Task<AnswerReport> RunAsync()
    {
        var answers = new ConcurrentDictionary<(string User, string Question), Answer>();
        var sources = new ConcurrentBag<(string User, string File)>();
        var times = new ConcurrentBag<TimeSpan>();

        var all = questions.WithAnswer.Select(q => (q.User, q.Question)).Concat(questions.WithoutAnswer.Select(q => (q.User, q.Question)));
        await Parallel.ForEachAsync(all, new ParallelOptions { MaxDegreeOfParallelism = ParallelQuestions }, async (key, cancel) =>
        {
            var clock = Stopwatch.StartNew();
            answers[key] = await service.AskAsync(users[key.User], new SearchRequest(key.Question), onPrepared: prepared =>
            {
                foreach (var source in prepared.Sources)
                    sources.Add((key.User, source.Chunk.SourceFile));
            }, cancel: cancel);
            times.Add(clock.Elapsed);
        });

        return new AnswerReport(
            [.. questions.WithAnswer.Select(question => Judge(question, answers[(question.User, question.Question)]))],
            [.. questions.WithoutAnswer.Select(question => (question, answers[(question.User, question.Question)]))],
            sources.Count,
            [.. sources.Where(source => !questions.MaySee(source.User, source.File)).Select(source => $"{source.User}: {source.File}").Distinct().Order()],
            [.. times]);
    }

    internal static AnsweredResult Judge(AnsweredQuestion question, Answer answer) => new(
        question, answer,
        question.AnswerMustSay.All(expected => Says(answer.Text, expected)),
        answer.Sources.Any(source => source.Chunk.SourceFile == question.Document));

    /// <summary>"8%" must not be found inside "82.8%", nor "$150" inside "$1,500" or "$150,000".</summary>
    internal static bool Says(string answer, string expected) =>
        Regex.IsMatch(Clean(answer), $@"(?<![\w.,]){Regex.Escape(Clean(expected))}(?!\w|[.,]\d)", RegexOptions.IgnoreCase);

    /// <summary>Models like special spaces and hyphens. They look the same, but compare as different.</summary>
    /// <remarks>"$19m" and "$19 million" are the same amount too. The documents use both.</remarks>
    private static string Clean(string text) =>
        Millions.Replace(Hyphens.Replace(Spaces.Replace(text, " "), "-"), " million").Trim();

    [GeneratedRegex(@"[\s\u00A0\u202F\u2009]+")]
    private static partial Regex Spaces { get; }

    [GeneratedRegex(@"[\u2010\u2011\u2012\u2013\u2212]")]
    private static partial Regex Hyphens { get; }

    [GeneratedRegex(@"(?<=[$€][\d,.]*\d) ?m\b")]
    private static partial Regex Millions { get; }
}
