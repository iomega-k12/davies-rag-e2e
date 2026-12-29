using Qdrant.Client;
using Rag.Cli;
using Rag.Cli.Commands;
using Rag.Core.Configuration;
using Rag.Core.Evaluation;

const string Help = """
    Commands:
      generate            Write the sample documents and their PDFs. Finished text is reused.
      generate --reset    Write all the text again. This calls the LLM for every section.
      ingest              Store new and changed PDFs in Qdrant, and hide deleted ones.
      ingest --force      Process every PDF again, for example after changing how they are split.
      schedule            Run ingest now and then on a schedule, until you press Ctrl+C.
      purge               Count the hidden chunks of old and deleted PDFs.
      purge --yes         Delete the hidden chunks for good.
      evaluate all        Run all the measurements below, and show every target in one table.
      evaluate            Measure the search: quality, speed and access.
      evaluate answers    Measure the written answers. This calls the LLM for each of the 35 test questions.
      evaluate routing    Measure how questions are understood and where they are searched. This calls the LLM too.
      evaluate ranking    Measure the order of the results before and after reranking.
      evaluate guardrails Measure what the guards stop, and what they let through. This calls the LLM too.
      evaluate cache      Measure which questions the cache treats as equal. This calls the LLM too.
      evaluate sql        Measure the answers from the customer database, and try to change it. This calls the LLM too.
      evaluate federation Measure answers from several sources, and what would be sent online. This calls the LLM, and uses 3 online searches.
      cache               Count the answers in the cache.
      cache --clear       Delete them.
      ask --user us|eu|exec "question"
                          Write an answer with its sources, from documents the user may see.
      ask --user us|eu|exec
                          The same as a chat, with follow-up questions such as "What about travel?".
      search --user us|eu|exec "question"
                          Show the chunks that best match a question, among those the user may see.

    Options for ask and search, before the question:
      --product home|auto|travel                      Only one product.
      --category us_policy|eu_policy|financial        Only one category.
      --mode semantic|keyword|hybrid|all              Search only. The default is hybrid.
      --show-prompt                                   Ask only. Show the text sent to the LLM.
      --show-ranking                                  Ask only. Show the order before and after reranking.
      --no-rerank                                     Ask only. Keep the order of the search, to compare.
      --no-cache                                      Ask only. Neither read nor store answers in the cache.
      --no-web                                        Ask only. Never search online, even if the question asks for it.
      --test-draft "text"                             Ask only. Check this text in place of the first draft.
    """;

// Without this, some consoles print "?" instead of "€".
Console.OutputEncoding = System.Text.Encoding.UTF8;

try
{
    return args switch
    {
        ["generate"] => await GenerateCommand.RunAsync(ProjectPaths.Find(), reset: false),
        ["generate", "--reset"] => await GenerateCommand.RunAsync(ProjectPaths.Find(), reset: true),
        ["ingest"] => await WithQdrantAsync((paths, settings, rules, qdrant) => IngestCommand.RunAsync(paths, settings, rules, qdrant, force: false)),
        ["ingest", "--force"] => await WithQdrantAsync((paths, settings, rules, qdrant) => IngestCommand.RunAsync(paths, settings, rules, qdrant, force: true)),
        ["schedule"] => await WithQdrantAsync(ScheduleCommand.RunAsync),
        ["purge"] => await WithQdrantAsync((_, _, rules, qdrant) => PurgeCommand.RunAsync(rules, qdrant, confirmed: false)),
        ["purge", "--yes"] => await WithQdrantAsync((_, _, rules, qdrant) => PurgeCommand.RunAsync(rules, qdrant, confirmed: true)),
        ["evaluate", "all"] => await MeasureAsync(EvaluateAllCommand.RunAsync),
        ["evaluate"] => await MeasureAsync(EvaluateCommand.RunAsync),
        ["evaluate", "answers"] => await MeasureAsync(EvaluateAnswersCommand.RunAsync),
        ["evaluate", "cache"] => await MeasureAsync(EvaluateCacheCommand.RunAsync),
        ["evaluate", "federation"] => await MeasureAsync(EvaluateFederationCommand.RunAsync),
        ["evaluate", "guardrails"] => await MeasureAsync(EvaluateGuardrailsCommand.RunAsync),
        ["evaluate", "ranking"] => await MeasureAsync(EvaluateRankingCommand.RunAsync),
        ["evaluate", "routing"] => await MeasureAsync(EvaluateRoutingCommand.RunAsync),
        ["evaluate", "sql"] => await MeasureAsync(EvaluateSqlCommand.RunAsync),
        ["cache"] => await CacheCommand.RunAsync(Settings.Load(ProjectPaths.Find().EnvFile), clear: false),
        ["cache", "--clear"] => await CacheCommand.RunAsync(Settings.Load(ProjectPaths.Find().EnvFile), clear: true),
        ["ask", .. var words] when AskOptions.Parse(words) is { } options => await WithQdrantAsync(
            (paths, settings, rules, qdrant) => AskCommand.RunAsync(paths, settings, rules, qdrant, options)),
        ["search", .. var words] when SearchOptions.Parse(words) is { } options => await WithQdrantAsync(
            (_, settings, rules, qdrant) => SearchCommand.RunAsync(settings, rules, qdrant, options)),
        _ => ShowHelp(),
    };
}
catch (Exception ex) when (ErrorMessages.For(ex) is not null)
{
    Console.Error.WriteLine($"\nStopped: {ErrorMessages.For(ex)}");
    return 1;
}

static async Task<int> WithQdrantAsync(Func<ProjectPaths, Settings, FolderRules, QdrantClient, Task<int>> command)
{
    var rules = FolderRules.Load(Path.Combine(AppContext.BaseDirectory, "folders.json"));
    var paths = ProjectPaths.Find();
    var settings = Settings.Load(paths.EnvFile);
    using var qdrant = new QdrantClient(settings.QdrantHost, settings.QdrantPort);
    return await command(paths, settings, rules, qdrant);
}

static Task<int> MeasureAsync(Func<ProjectPaths, Settings, FolderRules, QdrantClient, ScoreCard, Task<int>> measurement) =>
    WithQdrantAsync((paths, settings, rules, qdrant) => measurement(paths, settings, rules, qdrant, new ScoreCard(Console.Out)));

int ShowHelp()
{
    Console.WriteLine(Help);
    return args.Length == 0 ? 0 : 1;
}
