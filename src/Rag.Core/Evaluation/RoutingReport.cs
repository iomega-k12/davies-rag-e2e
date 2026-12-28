using Rag.Core.Routing;

namespace Rag.Core.Evaluation;

/// <param name="Expected">The sources that hold the answer.</param>
/// <param name="IsUnderstood">Always true for a question without a chat before it.</param>
public sealed record RoutedResult(string Question, string[] Expected, QueryPlan Plan, bool IsUnderstood = true)
{
    public bool HasRightSource => Expected.All(Plan.Sources.Contains);
    public bool HasOnlyRightSource => HasRightSource && Plan.Sources.Count == Expected.Length;
    public bool IsRight => HasRightSource && IsUnderstood;
}

/// <summary>What <see cref="RoutingEvaluator"/> measured.</summary>
/// <param name="Missed">Questions whose right chunk isn't in the top 5 of a planned search.</param>
/// <param name="Leaks">Restricted sources that were chosen or found. Must be empty.</param>
public sealed record RoutingReport(
    IReadOnlyList<RoutedResult> Routed, IReadOnlyList<RoutedResult> FollowUps,
    int Searched, IReadOnlyList<string> Missed, IReadOnlyList<string> Leaks, IReadOnlyList<TimeSpan> PlanTimes)
{
    /// <summary>90% of 20 questions.</summary>
    public const double RoutingTarget = 0.9;

    /// <summary>What Stage A reached without a planner.</summary>
    public const int SearchTarget = 27;

    public int Found => Searched - Missed.Count;
    public bool MeetsRouting => Routed.Count(result => result.HasRightSource) >= RoutingTarget * Routed.Count;
    public bool MeetsSearch => Found >= SearchTarget;
    public bool MeetsAccess => Leaks.Count == 0;
    public TimeSpan Time95 => PlanTimes.Order().ElementAt((int)Math.Ceiling(PlanTimes.Count * 0.95) - 1);
}
