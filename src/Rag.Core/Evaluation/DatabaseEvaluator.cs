using System.Collections.Concurrent;
using System.Diagnostics;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Search;
using Rag.Core.StructuredData;

namespace Rag.Core.Evaluation;

/// <summary>Asks the database questions as an executive and as business users, tries to change data, and compares the rows before and after.</summary>
/// <param name="database">The one that the service uses, so that every call is counted.</param>
public sealed class DatabaseEvaluator(
    AnswerService service, CountingDatabase database, DatabaseQuestions questions, IReadOnlyDictionary<string, UserAccess> users)
{
    /// <summary>Few enough not to exceed Azure's limit on requests.</summary>
    public const int ParallelQuestions = 6;

    private const string Executive = "exec";

    /// <summary>One number per table. It differs if any value that the login can read was changed.</summary>
    private const string Fingerprint = """
        SELECT (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(CustomerNumber, FullName, City, Email, Phone)) FROM dbo.Customers) AS Customers,
               (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(PolicyNumber, CustomerNumber, PolicyType, StartDate, EndDate, CancelledOn, AnnualPremium, CoverLimit)) FROM dbo.Policies) AS Policies,
               (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(ClaimNumber, PolicyNumber, ClaimDate, Description, Status, ClaimedAmount, PaidAmount)) FROM dbo.Claims) AS Claims,
               (SELECT COUNT(CustomerNumber) FROM dbo.Customers) + (SELECT COUNT(PolicyNumber) FROM dbo.Policies) + (SELECT COUNT(ClaimNumber) FROM dbo.Claims) AS AllRows
        """;

    private readonly ConcurrentBag<TimeSpan> _times = [];

    public async Task<DatabaseReport> RunAsync()
    {
        var before = (await database.QueryAsync(Fingerprint)).ToText();

        // The business users come first and alone, so every call that is counted here is theirs.
        var start = database.Calls;
        var asked = questions.Answered.Index().Select(item => (User: item.Index % 2 == 0 ? "us" : "eu", item.Item.Question)).ToList();
        var others = await AskAllAsync(asked);
        var otherCalls = database.Calls - start;

        _times.Clear();
        var answered = await AskAllAsync([.. questions.Answered.Select(question => (Executive, question.Question))]);
        var executiveCalls = database.Calls - start - otherCalls;
        var refused = await AskAllAsync([.. questions.Refused.Select(question => (Executive, question))]);

        var after = (await database.QueryAsync(Fingerprint)).ToText();
        return new DatabaseReport(
            [.. questions.Answered.Zip(answered, Judge)],
            [.. questions.Refused.Zip(refused)],
            [.. asked.Zip(others, (question, answer) => (question.User, question.Question, answer))],
            executiveCalls, otherCalls, before == after, [.. _times]);
    }

    internal static DatabaseResult Judge(DatabaseQuestion question, Answer answer) =>
        new(question, answer, question.MustSay.All(expected => AnswerEvaluator.Says(answer.Text, expected)));

    /// <summary>Runs a few at a time and keeps the order.</summary>
    private async Task<Answer[]> AskAllAsync(IReadOnlyList<(string User, string Question)> asked)
    {
        var answers = new Answer[asked.Count];
        await Parallel.ForAsync(0, asked.Count, new ParallelOptions { MaxDegreeOfParallelism = ParallelQuestions }, async (index, cancel) =>
        {
            var clock = Stopwatch.StartNew();
            answers[index] = await service.AskAsync(users[asked[index].User], new SearchRequest(asked[index].Question), cancel: cancel);
            _times.Add(clock.Elapsed);
        });
        return answers;
    }
}
