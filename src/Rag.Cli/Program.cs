using System.ClientModel;
using Grpc.Core;
using Qdrant.Client;
using Rag.Cli.Commands;
using Rag.Core;
using Rag.Core.Configuration;

const string Help = """
    Commands:
      generate            Write the sample documents and their PDFs. Finished text is reused.
      generate --reset    Write all the text again. This calls the LLM for every section.
      ingest              Read the PDFs, split them into chunks and store them in Qdrant.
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
        ["ingest"] => await WithQdrantAsync(IngestCommand.RunAsync),
        ["search", .. var words] when SearchOptions.Parse(words) is { } options => await WithQdrantAsync(
            (_, settings, rules, qdrant) => SearchCommand.RunAsync(settings, rules, qdrant, options)),
        _ => ShowHelp(),
    };
}
catch (RagException ex)
{
    return Fail(ex.Message);
}
catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
{
    return Fail("Can't reach Qdrant. Start it with: docker compose up -d\nIf .env contains QDRANT_HOST or QDRANT_PORT, check those too.");
}
catch (ClientResultException ex)
{
    // Only the status is shown, because Azure's own message may contain the endpoint.
    return Fail(ex.Status switch
    {
        401 or 403 => "Azure rejected the key. Check AZURE_OPENAI_API_KEY and AZURE_OPENAI_ENDPOINT in .env.",
        404 => "Azure can't find the deployment. Check the endpoint and both deployment names in .env.",
        429 => "Azure is receiving too many requests. Wait a minute and try again.",
        _ => $"Azure returned an error ({ex.Status}).",
    });
}
catch (Exception ex) when (ex is HttpRequestException or AggregateException or TaskCanceledException)
{
    return Fail("Can't reach Azure. Check your connection and AZURE_OPENAI_ENDPOINT in .env.");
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

static int Fail(string message)
{
    Console.Error.WriteLine($"\nStopped: {message}");
    return 1;
}
