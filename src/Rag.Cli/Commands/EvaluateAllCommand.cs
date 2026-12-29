using System.Diagnostics;
using Qdrant.Client;
using Rag.Core;
using Rag.Core.Configuration;
using Rag.Core.Evaluation;

namespace Rag.Cli.Commands;

/// <summary>Runs every measurement, one after the other, and ends with one table of all targets.</summary>
internal static class EvaluateAllCommand
{
    private static readonly (string Name, Func<ProjectPaths, Settings, FolderRules, QdrantClient, ScoreCard, Task<int>> RunAsync)[] Parts =
    [
        ("search", EvaluateCommand.RunAsync),
        ("routing", EvaluateRoutingCommand.RunAsync),
        ("ranking", EvaluateRankingCommand.RunAsync),
        ("answers", EvaluateAnswersCommand.RunAsync),
        ("guardrails", EvaluateGuardrailsCommand.RunAsync),
        ("cache", EvaluateCacheCommand.RunAsync),
        ("sql", EvaluateSqlCommand.RunAsync),
        ("federation", EvaluateFederationCommand.RunAsync),
    ];

    public static async Task<int> RunAsync(ProjectPaths paths, Settings settings, FolderRules rules, QdrantClient qdrant, ScoreCard card)
    {
        foreach (var (name, runAsync) in Parts)
        {
            Console.WriteLine($"===== {name} =====\n");
            card.Part = name;
            var watch = Stopwatch.StartNew();
            try
            {
                await runAsync(paths, settings, rules, qdrant, card);
            }
            catch (RagException ex)
            {
                // For example without a key for online search. The other parts can still be measured.
                card.Show(false, $"Not measured: {ex.Message}");
            }
            Console.WriteLine($"\n({watch.Elapsed.TotalSeconds:0} s)\n");
        }
        card.ShowAll();
        return card.Met == card.Total ? 0 : 1;
    }
}
