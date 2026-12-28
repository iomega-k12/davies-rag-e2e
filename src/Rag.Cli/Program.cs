using Qdrant.Client;
using Rag.Cli;
using Rag.Cli.Commands;
using Rag.Core.Configuration;

const string Help = """
    Commands:
      generate            Write the sample documents and their PDFs. Finished text is reused.
      generate --reset    Write all the text again. This calls the LLM for every section.
      ingest              Store new and changed PDFs in Qdrant, and hide deleted ones.
      ingest --force      Process every PDF again, for example after changing how they are split.
      schedule            Run ingest now and then on a schedule, until you press Ctrl+C.
      purge               Count the hidden chunks of old and deleted PDFs.
      purge --yes         Delete the hidden chunks for good.
      evaluate            Measure quality, speed and access with the test questions.
      search --user us|eu|exec "question"
                          Show the chunks that best match a question, among those the user may see.

    Search options, before the question:
      --mode semantic|keyword|hybrid|all              How to search. The default is hybrid.
      --product home|auto|travel                      Only one product.
      --category us_policy|eu_policy|financial        Only one category.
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
        ["evaluate"] => await WithQdrantAsync(EvaluateCommand.RunAsync),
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

int ShowHelp()
{
    Console.WriteLine(Help);
    return args.Length == 0 ? 0 : 1;
}
