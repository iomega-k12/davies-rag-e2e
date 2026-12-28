namespace Rag.Core.Configuration;

/// <summary>Where things are in the repository.</summary>
public sealed class ProjectPaths(string root)
{
    public string EnvFile => Path.Combine(root, ".env");
    public string Data => Path.Combine(root, "data");
    public string Content => Path.Combine(Data, "content");
    public string OcrLanguages => Path.Combine(Data, "tessdata");

    /// <summary>Looks for the solution file in the current folder, then in each folder above it.</summary>
    public static ProjectPaths Find()
    {
        for (var folder = new DirectoryInfo(Environment.CurrentDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "EnterpriseRag.slnx")))
                return new ProjectPaths(folder.FullName);
        }

        throw new RagException("Run this from the repository folder.");
    }
}
