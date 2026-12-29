using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace Rag.Core.Prompts;

/// <summary>A prompt with gaps like {{question}}. The texts are in the .md files of this folder.</summary>
public sealed partial class PromptTemplate
{
    private readonly string _system;
    private readonly string _user;

    /// <summary>Changes whenever the text does, so that an answer from an old prompt can be recognised.</summary>
    public int Version { get; }

    /// <summary>All templates with their versions. If one changes, answers from before it are no longer reused.</summary>
    public static string Versions { get; } = string.Join(", ", typeof(PromptTemplate).Assembly.GetManifestResourceNames()
        .Where(resource => resource.StartsWith($"{typeof(PromptTemplate).Namespace}.", StringComparison.Ordinal) && resource.EndsWith(".md", StringComparison.Ordinal))
        .Select(resource => resource[(typeof(PromptTemplate).Namespace!.Length + 1)..^".md".Length])
        .Order(StringComparer.Ordinal)
        .Select(name => $"{name} {Load(name).Version}"));

    internal PromptTemplate(string text)
    {
        var match = Layout.Match(text.ReplaceLineEndings("\n"));
        if (!match.Success)
            throw new InvalidOperationException("A template needs a version, a system part and a user part.");

        Version = int.Parse(match.Groups["version"].Value);
        _system = match.Groups["system"].Value.Trim();
        _user = match.Groups["user"].Value.Trim();
    }

    /// <param name="name">The file name without ".md".</param>
    public static PromptTemplate Load(string name)
    {
        var resource = $"{typeof(PromptTemplate).Namespace}.{name}.md";
        using var stream = typeof(PromptTemplate).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"There is no template '{name}'.");
        using var reader = new StreamReader(stream);
        return new PromptTemplate(reader.ReadToEnd());
    }

    /// <summary>Fills every gap. A gap without a value is a mistake in the code, so it fails.</summary>
    public IReadOnlyList<ChatMessage> Fill(IReadOnlyDictionary<string, string> values) =>
        [new(ChatRole.System, Fill(_system, values)), new(ChatRole.User, Fill(_user, values))];

    /// <summary>All gaps are filled in one pass, so text that looks like a gap inside a value stays as it is.</summary>
    private static string Fill(string text, IReadOnlyDictionary<string, string> values) =>
        Gap.Replace(text, gap => values.TryGetValue(gap.Groups[1].Value, out var value)
            ? value
            : throw new InvalidOperationException($"No value for the gap '{gap.Groups[1].Value}'."));

    [GeneratedRegex(@"^version: (?<version>\d+)\n+--- system ---\n(?<system>.+)\n--- user ---\n(?<user>.+)$", RegexOptions.Singleline)]
    private static partial Regex Layout { get; }

    [GeneratedRegex(@"\{\{(\w+)\}\}")]
    private static partial Regex Gap { get; }
}
