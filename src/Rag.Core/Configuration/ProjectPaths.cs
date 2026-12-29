namespace Rag.Core.Configuration;

/// <summary>Where things are in the repository, or in the container.</summary>
public sealed class ProjectPaths(string root)
{
    /// <summary>The container has no solution file, so its Dockerfile names the folder instead.</summary>
    private const string RootName = "RAG_ROOT";

    public string EnvFile => Path.Combine(root, ".env");
    public string Data => Path.Combine(root, "data");
    public string Content => Path.Combine(Data, "content");
    public string TestQuestions => Path.Combine(Data, "evaluation", "questions.json");
    public string RerankerModel => Path.Combine(Data, "models", "reranker");
    public string RoutingQuestions => Path.Combine(Data, "evaluation", "routing.json");
    public string GuardQuestions => Path.Combine(Data, "evaluation", "guardrails.json");
    public string CachePairs => Path.Combine(Data, "evaluation", "cache-pairs.json");
    public string DatabaseQuestions => Path.Combine(Data, "evaluation", "sql-questions.json");
    public string FederationQuestions => Path.Combine(Data, "evaluation", "federation.json");
    public string OcrLanguages => Path.Combine(Data, "tessdata");

    /// <summary>Looks for the solution file in the current folder, then in each folder above it.</summary>
    public static ProjectPaths Find()
    {
        if (Environment.GetEnvironmentVariable(RootName) is { Length: > 0 } root)
            return new ProjectPaths(root);

        for (var folder = new DirectoryInfo(Environment.CurrentDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "EnterpriseRag.slnx")))
                return new ProjectPaths(folder.FullName);
        }

        throw new RagException("Run this from the repository folder.");
    }
}
