using System.Diagnostics;
using Rag.Core.Access;
using Rag.Core.Answering;
using Rag.Core.Routing;
using Rag.Core.Search;

namespace Rag.Core.Federation;

/// <summary>Asks all sources of a plan at the same time. One that fails doesn't stop the others.</summary>
/// <param name="timeLimit">For each source. The standard is 30 seconds.</param>
public sealed class FederatedSearch(PolicyDocuments documents, IReadOnlyList<IKnowledgeSource> others, TimeSpan? timeLimit = null)
{
    private readonly TimeSpan _timeLimit = timeLimit ?? TimeSpan.FromSeconds(30);

    public async Task<FoundSources> SearchAsync(
        UserAccess user, SearchRequest request, QueryPlan plan, IProgress<PipelineStep>? progress = null, CancellationToken cancel = default)
    {
        IReadOnlyList<IKnowledgeSource> chosen = [.. new IKnowledgeSource[] { documents }.Concat(others).Where(source => source.IsChosen(plan))];
        var asked = await Task.WhenAll(chosen.Select(source => AskAsync(source, user, request, plan, progress, cancel)));

        // "Not found" would be wrong if nobody could look. The first source is the most important one.
        if (asked.Length > 0 && asked.All(source => source.Error is not null))
            throw asked[0].Error!;

        var findings = asked.Where(source => source.Findings is not null).Select(source => source.Findings!).ToList();
        IReadOnlyList<SearchResult> results = [.. findings.SelectMany(found => found.Results)];
        var isRefused = findings.Any(found => found.ChangeRefused);

        // The planner may have looked in the wrong place. A filter that the user set stays.
        if (plan.IsNarrowed && !isRefused && !results.Any(result => !result.IsFromWeb) && !asked.Any(source => source.Source == documents && source.Error is not null))
        {
            var clock = Stopwatch.StartNew();
            var all = await documents.FindAsync(user, request with { Question = plan.Question, MoreSearches = plan.MoreSearches }, cancel);
            progress?.Report(new PipelineStep("Search all", all.Detail, clock.Elapsed));
            results = [.. results, .. all.Results];
        }

        return new FoundSources(plan.Question, [.. results.Where(result => result is { IsFromDatabase: false, IsFromWeb: false })])
        {
            Records = [.. results.Where(result => result.IsFromDatabase)],
            Pages = [.. results.Where(result => result.IsFromWeb)],
            ChangeRefused = isRefused,
            Unavailable = [.. asked.Where(source => source.Error is not null).Select(source => source.Source)],
            Notes = [.. asked.Select(source => source.Error is null ? source.Findings!.Note : source.Source.MissingNote).OfType<string>()],
        };
    }

    private async Task<(IKnowledgeSource Source, SourceFindings? Findings, Exception? Error)> AskAsync(
        IKnowledgeSource source, UserAccess user, SearchRequest request, QueryPlan plan, IProgress<PipelineStep>? progress, CancellationToken cancel)
    {
        var clock = Stopwatch.StartNew();
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limited.CancelAfter(_timeLimit);
        try
        {
            var found = await source.FindAsync(user, request, plan, limited.Token);
            progress?.Report(new PipelineStep(source.Step, found.Detail, clock.Elapsed));
            return (source, found, null);
        }
        catch (Exception ex) when (!cancel.IsCancellationRequested)
        {
            progress?.Report(new PipelineStep(source.Step, "not available, so its part is missing", clock.Elapsed));
            return (source, null, ex is OperationCanceledException ? new RagException($"A search took longer than {_timeLimit.TotalSeconds:0} seconds. Please try again.", ex) : ex);
        }
    }
}
